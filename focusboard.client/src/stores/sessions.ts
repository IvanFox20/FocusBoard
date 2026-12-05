import { defineStore } from 'pinia'
import { computed, ref } from 'vue'
import { sessionsApi } from '@/api/sessions'
import { useSettingsStore } from './settings'
import { useTasksStore } from './tasks'
import type {
  ActiveSessionDto,
  SessionDto,
  SessionMode,
} from '@/types'

const LAST_TASK_KEY = 'focusboard:lastFocusTask'
const FOCUS_COUNT_KEY = 'focusboard:focusCount'

export const useSessionsStore = defineStore('sessions', () => {
  const active = ref<ActiveSessionDto | null>(null)
  const now = ref(Date.now())
  const starting = ref(false)
  const finishing = ref(false)
  let intervalId: ReturnType<typeof setInterval> | null = null

  // Источник правды — endsAt. remaining вычисляется от него,
  // поэтому таймер не «уплывает» при неактивной вкладке.
  const endsAt = computed(() => {
    if (!active.value) return null
    return (
      new Date(active.value.startedAt).getTime() +
      active.value.plannedDurationSeconds * 1000
    )
  })

  const remaining = computed(() => {
    if (!endsAt.value) return 0
    return Math.max(0, Math.floor((endsAt.value - now.value) / 1000))
  })

  const progress = computed(() => {
    if (!active.value || active.value.plannedDurationSeconds === 0) return 0
    return Math.min(
      1,
      Math.max(0, 1 - remaining.value / active.value.plannedDurationSeconds),
    )
  })

  const isRunning = computed(() => active.value !== null)

  function startTicking() {
    stopTicking()
    intervalId = setInterval(() => {
      now.value = Date.now()
      if (active.value && remaining.value === 0 && !finishing.value) {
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
      // eslint-disable-next-line no-console
      console.error('Failed to finish session:', e)
    } finally {
      active.value = null
      finishing.value = false
    }

    // Прогресс задач изменился — обновить списки
    const tasksStore = useTasksStore()
    void tasksStore.fetchAll()

    // Авто-старт только при успешном завершении (не при ручном прерывании)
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
            /* ignore — user can start manually */
          }
        } else {
          try {
            await start(null, 'ShortBreak')
          } catch {
            /* ignore */
          }
        }
      } else if (useLongBreak) {
        // Счётчик сбрасываем, даже если перерыв не стартует автоматически
        resetFocusCount()
      }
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

  function toActive(s: SessionDto): ActiveSessionDto {
    const elapsed = Math.floor(
      (Date.now() - new Date(s.startedAt).getTime()) / 1000,
    )
    return {
      id: s.id,
      taskItemId: s.taskItemId,
      mode: s.mode,
      startedAt: s.startedAt,
      plannedDurationSeconds: s.plannedDurationSeconds,
      remainingSeconds: Math.max(0, s.plannedDurationSeconds - elapsed),
      elapsedSeconds: elapsed,
    }
  }

  function incrementFocusCount(): number {
    const current =
      parseInt(localStorage.getItem(FOCUS_COUNT_KEY) ?? '0', 10) || 0
    const next = current + 1
    localStorage.setItem(FOCUS_COUNT_KEY, String(next))
    return next
  }

  function resetFocusCount() {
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
    starting,
    finishing,
    fetchActive,
    start,
    interrupt,
    finishSession,
    formatTime,
  }
})
