import { defineStore } from 'pinia'
import { computed, ref } from 'vue'
import { sessionsApi } from '@/api/sessions'
import { useSettingsStore } from './settings'
import { useTasksStore } from './tasks'
import type { ActiveSessionDto, SessionDto, SessionMode } from '@/types'

const LAST_TASK_KEY = 'focusboard:lastFocusTask'
const FOCUS_COUNT_KEY = 'focusboard:focusCount'

export const useSessionsStore = defineStore('sessions', () => {
  const active = ref<ActiveSessionDto | null>(null)
  const now = ref(Date.now())
  const starting = ref(false)
  const finishing = ref(false)
  const pausing = ref(false)
  const focusCount = ref(
    parseInt(localStorage.getItem(FOCUS_COUNT_KEY) ?? '0', 10) || 0,
  )
  let intervalId: ReturnType<typeof setInterval> | null = null

  const isPaused = computed(() => active.value?.pausedAt != null)

  const endsAt = computed(() => {
    if (!active.value) return null
    return (
      new Date(active.value.startedAt).getTime() +
      (active.value.plannedDurationSeconds + active.value.totalPausedSeconds) * 1000
    )
  })

  const remaining = computed(() => {
    if (!endsAt.value) return 0
    const anchor = active.value?.pausedAt
      ? new Date(active.value.pausedAt).getTime()
      : now.value
    return Math.max(0, Math.floor((endsAt.value - anchor) / 1000))
  })

  const progress = computed(() => {
    if (!active.value || active.value.plannedDurationSeconds === 0) return 0
    return Math.min(
      1,
      Math.max(0, 1 - remaining.value / active.value.plannedDurationSeconds),
    )
  })

  const isRunning = computed(() => active.value !== null)

  const isBusy = computed(
  () => finishing.value || skipping.value || pausing.value || starting.value,
)

  function startTicking() {
    stopTicking()
    intervalId = setInterval(() => {
      now.value = Date.now()
      if (
        active.value &&
        !isPaused.value &&
        remaining.value === 0 &&
        !finishing.value
      ) {
        void finishSession('complete')
      }
    }, 500)
  }

  function stopTicking() {
    if (intervalId !== null) {
      clearInterval(intervalId)
      intervalId = null
    }
  }

  async function fetchActive() {
    try {
      const result = await sessionsApi.getActive()
      active.value = result
      now.value = Date.now()
      if (result) startTicking()
      else stopTicking()
    } catch {
      active.value = null
      stopTicking()
    }
  }

  async function start(taskItemId: number | null, mode: SessionMode) {
    starting.value = true
    try {
      const session = await sessionsApi.start({ taskItemId, mode })
      active.value = toActive(session)
      now.value = Date.now()
      startTicking()
      if (mode === 'Focus' && taskItemId !== null) {
        localStorage.setItem(LAST_TASK_KEY, String(taskItemId))
      }
    } finally {
      starting.value = false
    }
  }

  async function pause() {
    if (!active.value || isPaused.value || pausing.value) return
    pausing.value = true
    try {
      const session = await sessionsApi.pause(active.value.id)
      active.value = toActive(session)
      now.value = Date.now()
    } finally {
      pausing.value = false
    }
  }

  async function resume() {
    if (!active.value || !isPaused.value || pausing.value) return
    pausing.value = true
    try {
      const session = await sessionsApi.resume(active.value.id)
      active.value = toActive(session)
      now.value = Date.now()
    } finally {
      pausing.value = false
    }
  }

  async function finishSession(action: 'complete' | 'interrupt') {
    if (!active.value || finishing.value) return
    const finished = { ...active.value }
    finishing.value = true
    stopTicking()
    try {
      if (action === 'complete') {
        await sessionsApi.complete(finished.id)
      } else {
        await sessionsApi.interrupt(finished.id)
      }
    } catch (e) {
      console.error('Failed to finish session:', e)
    } finally {
      active.value = null
      finishing.value = false
    }

    const tasksStore = useTasksStore()
    void tasksStore.fetchAll()

    if (action === 'complete') {
      await maybeAutoStart(finished)
    }
  }

  async function maybeAutoStart(finished: ActiveSessionDto) {
    const settingsStore = useSettingsStore()
    const settings = settingsStore.settings
    if (!settings) return

    if (finished.mode === 'Focus') {
      const count = incrementFocusCount()
      const useLongBreak = count >= settings.sessionsBeforeLongBreak

      if (settings.autoStartBreak) {
        if (useLongBreak) {
          resetFocusCount()
          try {
            await start(null, 'LongBreak')
          } catch {
            /* ignore */
          }
        } else {
          try {
            await start(null, 'ShortBreak')
          } catch {
            /* ignore */
          }
        }
      }
      // Если autoStartBreak = false — счётчик НЕ сбрасываем.
      // Он продолжит расти, пока пользователь вручную не запустит Long break
      // (или не сбросит его через кнопку в UI).
    } else if (settings.autoStartNextFocus) {
      const lastTaskRaw = localStorage.getItem(LAST_TASK_KEY)
      const lastTaskId = lastTaskRaw ? parseInt(lastTaskRaw, 10) : null
      try {
        await start(Number.isFinite(lastTaskId) ? lastTaskId : null, 'Focus')
      } catch {
        /* ignore */
      }
    }
  }

  async function interrupt() {
    await finishSession('interrupt')
  }

  const skipping = ref(false)
  const cooldownUntil = ref(0)

  async function skip() {
    if (!active.value || finishing.value || skipping.value) return
    if (Date.now() < cooldownUntil.value) return   

    skipping.value = true
    const skipped = { ...active.value }
    stopTicking()
    try {
      await sessionsApi.skip(skipped.id)
    }
    catch (e) {
      console.error('Failed to skip session:', e)
      skipping.value = false
      return
    }
    finally {
      active.value = null
      skipping.value = false
      cooldownUntil.value = Date.now() + 1500   
    }

    const tasksStore = useTasksStore()
    void tasksStore.fetchAll()

    const settingsStore = useSettingsStore()
    const settings = settingsStore.settings
    if (!settings) return

    if (skipped.mode === 'Focus') {
      // Skip фокуса = «один помидор в копилку» (неполный, но всё же)
      const count = incrementFocusCount()
      const useLongBreak = count >= settings.sessionsBeforeLongBreak

      if (useLongBreak) {
        resetFocusCount()
        try {
          await start(null, 'LongBreak')
        } catch { /* ignore */ }
      } else {
        try {
          await start(null, 'ShortBreak')
        } catch { /* ignore */ }
      }
    }
    else {
      const lastTaskRaw = localStorage.getItem(LAST_TASK_KEY)
      const lastTaskId = lastTaskRaw ? parseInt(lastTaskRaw, 10) : null
      try {
        await start(Number.isFinite(lastTaskId) ? lastTaskId : null, 'Focus')
      } catch { /* ignore */ }
    }
  }

  function toActive(s: SessionDto): ActiveSessionDto {
    const anchor = s.pausedAt ? new Date(s.pausedAt).getTime() : Date.now()
    const elapsed = Math.max(
      0,
      Math.floor((anchor - new Date(s.startedAt).getTime()) / 1000) -
        s.totalPausedSeconds,
    )
    return {
      id: s.id,
      taskItemId: s.taskItemId,
      mode: s.mode,
      startedAt: s.startedAt,
      pausedAt: s.pausedAt,
      totalPausedSeconds: s.totalPausedSeconds,
      plannedDurationSeconds: s.plannedDurationSeconds,
      remainingSeconds: Math.max(0, s.plannedDurationSeconds - elapsed),
      elapsedSeconds: elapsed,
    }
  }

  function incrementFocusCount(): number {
    focusCount.value += 1
    localStorage.setItem(FOCUS_COUNT_KEY, String(focusCount.value))
    return focusCount.value
  }

  function resetFocusCount() {
    focusCount.value = 0
    localStorage.removeItem(FOCUS_COUNT_KEY)
  }

  function formatTime(seconds: number): string {
    const m = Math.floor(seconds / 60).toString().padStart(2, '0')
    const s = (seconds % 60).toString().padStart(2, '0')
    return `${m}:${s}`
  }

  return {
    active,
    remaining,
    progress,
    isRunning,
    isBusy,
    isPaused,
    starting,
    finishing,
    pausing,
    focusCount,
    fetchActive,
    start,
    pause,
    resume,
    interrupt,
    skipping,
    skip,
    finishSession,
    resetFocusCount,
    formatTime,
  }
})
