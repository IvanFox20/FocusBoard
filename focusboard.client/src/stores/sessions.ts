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
const HEARTBEAT_MS = 30_000

export const useSessionsStore = defineStore('sessions', () => {
  // ── State ──────────────────────────────────────────────
  const active = ref<ActiveSessionDto | null>(null)
  const now = ref(Date.now())

  const starting = ref(false)
  const finishing = ref(false)
  const pausing = ref(false)
  const skipping = ref(false)

  const focusCount = ref(
    parseInt(localStorage.getItem(FOCUS_COUNT_KEY) ?? '0', 10) || 0,
  )

  let tickInterval: ReturnType<typeof setInterval> | null = null
  let heartbeatInterval: ReturnType<typeof setInterval> | null = null

  // ── Computed ───────────────────────────────────────────
  const isRunning = computed(() => active.value !== null)
  const isPaused = computed(() => active.value?.pausedAt != null)
  const isBusy = computed(
    () =>
      starting.value ||
      finishing.value ||
      pausing.value ||
      skipping.value,
  )

  const endsAt = computed(() => {
    if (!active.value) return null
    const planned = active.value.plannedDurationSeconds
    const paused = active.value.totalPausedSeconds
    if (!Number.isFinite(planned) || !Number.isFinite(paused)) return null
    const startedMs = new Date(active.value.startedAt).getTime()
    if (!Number.isFinite(startedMs)) return null
    return startedMs + (planned + paused) * 1000
  })

  const remaining = computed(() => {
    if (!endsAt.value) return 0
    const anchorMs = active.value?.pausedAt
      ? new Date(active.value.pausedAt).getTime()
      : now.value
    return Math.max(0, Math.floor((endsAt.value - anchorMs) / 1000))
  })

  const progress = computed(() => {
    if (!active.value || active.value.plannedDurationSeconds === 0) return 0
    return Math.min(
      1,
      Math.max(0, 1 - remaining.value / active.value.plannedDurationSeconds),
    )
  })

  // ── Ticking ────────────────────────────────────────────
  function startTicking() {
    stopTicking()
    tickInterval = setInterval(() => {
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
    if (tickInterval !== null) {
      clearInterval(tickInterval)
      tickInterval = null
    }
  }

  // ── Heartbeat ──────────────────────────────────────────
  function startHeartbeat() {
    stopHeartbeat()
    void sendHeartbeat()
    heartbeatInterval = setInterval(() => {
      void sendHeartbeat()
    }, HEARTBEAT_MS)
  }

  function stopHeartbeat() {
    if (heartbeatInterval !== null) {
      clearInterval(heartbeatInterval)
      heartbeatInterval = null
    }
  }

  async function sendHeartbeat() {
    if (!active.value) return
    try {
      await sessionsApi.heartbeat(active.value.id)
    } catch {
      // 404 — сессия уже закрыта на сервере (stale)
    }
  }

  if (typeof document !== 'undefined') {
    document.addEventListener('visibilitychange', () => {
      if (document.visibilityState === 'visible' && active.value) {
        void sendHeartbeat()
      }
    })
  }

  // ── Fetch active ───────────────────────────────────────
  async function fetchActive() {
    try {
      const result = await sessionsApi.getActive()
      active.value = result
      now.value = Date.now()
      if (result) {
        startTicking()
        startHeartbeat()
      } else {
        stopTicking()
        stopHeartbeat()
      }
    } catch {
      active.value = null
      stopTicking()
      stopHeartbeat()
    }
  }

  // ── Start / Pause / Resume ─────────────────────────────
  async function start(taskItemId: number | null, mode: SessionMode) {
    starting.value = true
    try {
      const session = await sessionsApi.start({ taskItemId, mode })
      active.value = toActive(session)
      now.value = Date.now()
      startTicking()
      startHeartbeat()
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

  // ── Finish / Interrupt / Skip ──────────────────────────
  async function finishSession(action: 'complete' | 'interrupt') {
    if (!active.value || finishing.value) return

    const finished = { ...active.value }
    finishing.value = true
    stopTicking()
    stopHeartbeat()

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

  async function interrupt() {
    await finishSession('interrupt')
  }

  async function skip() {
    if (!active.value || finishing.value || skipping.value) return

    const skipped = { ...active.value }
    skipping.value = true
    stopTicking()
    stopHeartbeat()

    try {
      await sessionsApi.skip(skipped.id)
    } catch (e) {
      console.error('Failed to skip session:', e)
      skipping.value = false
      return
    } finally {
      active.value = null
      skipping.value = false
    }

    const tasksStore = useTasksStore()
    void tasksStore.fetchAll()

    const settingsStore = useSettingsStore()
    const settings = settingsStore.settings
    if (!settings) return

    if (skipped.mode === 'Focus') {
      const count = incrementFocusCount()
      const useLongBreak = count >= settings.sessionsBeforeLongBreak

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
    } else {
      const lastTaskRaw = localStorage.getItem(LAST_TASK_KEY)
      const lastTaskId = lastTaskRaw ? parseInt(lastTaskRaw, 10) : null
      try {
        await start(Number.isFinite(lastTaskId) ? lastTaskId : null, 'Focus')
      } catch {
        /* ignore */
      }
    }
  }

  // ── Auto-start ─────────────────────────────────────────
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

  // ── Focus counter ──────────────────────────────────────
  function incrementFocusCount(): number {
    focusCount.value += 1
    localStorage.setItem(FOCUS_COUNT_KEY, String(focusCount.value))
    return focusCount.value
  }

  function resetFocusCount() {
    focusCount.value = 0
    localStorage.removeItem(FOCUS_COUNT_KEY)
  }

  // ── Helpers ────────────────────────────────────────────
  function toActive(s: SessionDto): ActiveSessionDto {
    const startedMs = new Date(s.startedAt).getTime()
    const anchorMs = s.pausedAt
      ? new Date(s.pausedAt).getTime()
      : Date.now()
    const elapsed = Math.max(
      0,
      Math.floor((anchorMs - startedMs) / 1000) - s.totalPausedSeconds,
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

  function formatTime(seconds: number): string {
    const safe = Math.max(0, Math.floor(seconds))
    const m = Math.floor(safe / 60).toString().padStart(2, '0')
    const sec = (safe % 60).toString().padStart(2, '0')
    return `${m}:${sec}`
  }

  // ── Reset (вызывается из App.vue при логауте) ─────────
  function $reset() {
    stopTicking()
    stopHeartbeat()

    active.value = null
    now.value = Date.now()

    starting.value = false
    finishing.value = false
    pausing.value = false
    skipping.value = false

    focusCount.value = 0
    localStorage.removeItem(FOCUS_COUNT_KEY)
    localStorage.removeItem(LAST_TASK_KEY)
  }

  // ── Return ─────────────────────────────────────────────
  return {
    // state
    active,
    starting,
    finishing,
    pausing,
    skipping,
    focusCount,

    // computed
    isRunning,
    isPaused,
    isBusy,
    remaining,
    progress,

    // actions
    fetchActive,
    start,
    pause,
    resume,
    skip,
    interrupt,
    finishSession,

    // counter
    resetFocusCount,

    // heartbeat
    sendHeartbeat,

    // utils
    formatTime,

    // reset
    $reset,
  }
})
