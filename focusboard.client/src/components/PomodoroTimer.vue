<script setup lang="ts">
import { computed } from 'vue'
import { useSessionsStore } from '@/stores/sessions'
import { useSettingsStore } from '@/stores/settings'
import { useTasksStore } from '@/stores/tasks'
import { SESSION_MODE_ICONS, SESSION_MODE_LABELS } from '@/types'

const sessionsStore = useSessionsStore()
const settingsStore = useSettingsStore()
const tasksStore = useTasksStore()

const activeTask = computed(() => {
    const id = sessionsStore.active?.taskItemId
    if (!id) return null
    return tasksStore.items.find((t) => t.id === id) ?? null
})

const modeClass = computed(() => sessionsStore.active?.mode.toLowerCase() ?? '')

const sessionsBeforeLong = computed(
    () => settingsStore.settings?.sessionsBeforeLongBreak ?? 4,
)

const longBreakDue = computed(
    () => sessionsStore.focusCount >= sessionsBeforeLong.value,
)

const counterLabel = computed(
    () => `${Math.min(sessionsStore.focusCount, sessionsBeforeLong.value)} / ${sessionsBeforeLong.value}`,
)
</script>

<template>
  <div v-if="sessionsStore.active" class="pomodoro-timer" :class="modeClass">
    <div class="timer-info">
      <div class="mode">
        {{ SESSION_MODE_ICONS[sessionsStore.active.mode] }}
        {{ SESSION_MODE_LABELS[sessionsStore.active.mode] }}
        <span v-if="sessionsStore.isPaused"
              class="paused-badge">⏸ Пауза</span>
      </div>
      <div v-if="activeTask" class="task-title">{{ activeTask.title }}</div>
      <div class="counter" :class="{ 'due': longBreakDue }">
        🍅 {{ counterLabel }}
        <span v-if="longBreakDue" class="due-hint">— пора длинный перерыв</span>
      </div>
    </div>

    <div class="timer-display">
      {{ sessionsStore.formatTime(sessionsStore.remaining) }}
    </div>

    <div class="controls">
      <button v-if="!sessionsStore.isPaused"
              class="pause-button"
              :disabled="sessionsStore.pausing"
              @click="sessionsStore.pause()">
        ⏸ {{ sessionsStore.pausing ? '...' : 'Пауза' }}
      </button>
      <button v-else
              class="resume-button"
              :disabled="sessionsStore.pausing"
              @click="sessionsStore.resume()">
        ▶ {{ sessionsStore.pausing ? '...' : 'Продолжить' }}
      </button>
      <button class="skip-button"
              :disabled="sessionsStore.finishing"
              title="Перейти к следующему состоянию"
              @click="sessionsStore.skip()">
        ⏭ {{ sessionsStore.finishing ? '...' : 'Пропустить' }}
      </button>
      <button class="stop-button"
              :disabled="sessionsStore.finishing"
              @click="sessionsStore.interrupt()">
        {{ sessionsStore.finishing ? '...' : 'Прервать' }}
      </button>
    </div>

    <div class="progress-bar">
      <div class="progress-fill"
           :style="{ width: `${sessionsStore.progress * 100}%` }" />
    </div>
  </div>
</template>

<style scoped>
  .pomodoro-timer {
    display: grid;
    grid-template-columns: 1fr auto 1fr;
    grid-template-rows: auto auto;
    align-items: center;
    gap: 0.75rem 1.5rem;
    padding: 1.25rem 1.5rem;
    border-radius: 8px;
    border: 1px solid #e2e8f0;
    background: #ffffff;
    margin-bottom: 1.5rem;
    color-scheme: only light;
  }

    .pomodoro-timer.focus {
      border-left: 4px solid #ef4444;
    }

    .pomodoro-timer.shortbreak {
      border-left: 4px solid #10b981;
    }

    .pomodoro-timer.longbreak {
      border-left: 4px solid #3b82f6;
    }

  .timer-info {
    display: flex;
    flex-direction: column;
    gap: 0.25rem;
    min-width: 0;
  }

  .mode {
    font-size: 0.75rem;
    font-weight: 600;
    text-transform: uppercase;
    letter-spacing: 0.05em;
    color: #64748b;
    display: flex;
    align-items: center;
    gap: 0.5rem;
  }

  .paused-badge {
    padding: 0.125rem 0.5rem;
    border-radius: 999px;
    background: #fef3c7;
    color: #92400e;
    font-size: 0.6875rem;
    text-transform: none;
    letter-spacing: 0;
  }

  .task-title {
    font-size: 0.875rem;
    font-weight: 500;
    color: #1e293b;
    overflow: hidden;
    text-overflow: ellipsis;
    white-space: nowrap;
  }

  .counter {
    font-size: 0.75rem;
    color: #64748b;
    font-variant-numeric: tabular-nums;
  }

    .counter.due {
      color: #dc2626;
      font-weight: 600;
    }

  .due-hint {
    font-weight: 400;
    margin-left: 0.25rem;
  }

  .timer-display {
    font-size: 2.5rem;
    font-weight: 700;
    font-variant-numeric: tabular-nums;
    color: #1e293b;
    min-width: 4ch;
    text-align: center;
  }

  .controls {
    display: flex;
    gap: 0.5rem;
    justify-content: flex-end;
  }

  .pause-button,
  .resume-button,
  .skip-button,
  .stop-button {
    padding: 0.5rem 1rem;
    border-radius: 4px;
    cursor: pointer;
    font-size: 0.875rem;
    font-family: inherit;
    white-space: nowrap;
  }

  .pause-button {
    border: 1px solid #fcd34d;
    background: #fffbeb;
    color: #b45309;
  }

    .pause-button:hover:not(:disabled) {
      background: #fef3c7;
    }

  .resume-button {
    border: 1px solid #86efac;
    background: #f0fdf4;
    color: #16a34a;
  }

    .resume-button:hover:not(:disabled) {
      background: #dcfce7;
    }

  .skip-button {
    border: 1px solid #c7d2fe;
    background: #eef2ff;
    color: #4f46e5;
  }

    .skip-button:hover:not(:disabled) {
      background: #e0e7ff;
    }

  .stop-button {
    border: 1px solid #fecaca;
    background: #fef2f2;
    color: #dc2626;
  }

    .stop-button:hover:not(:disabled) {
      background: #fee2e2;
    }

    .pause-button:disabled,
    .resume-button:disabled,
    .skip-button:disabled,
    .stop-button:disabled {
      opacity: 0.6;
      cursor: not-allowed;
    }

  .progress-bar {
    grid-column: 1 / -1;
    height: 6px;
    background: #e2e8f0;
    border-radius: 3px;
    overflow: hidden;
  }

  .progress-fill {
    height: 100%;
    background: #6366f1;
    transition: width 0.5s linear;
  }

  .pomodoro-timer.focus .progress-fill {
    background: #ef4444;
  }

  .pomodoro-timer.shortbreak .progress-fill {
    background: #10b981;
  }

  .pomodoro-timer.longbreak .progress-fill {
    background: #3b82f6;
  }

  .pomodoro-timer.focus:has(.paused-badge) .progress-fill,
  .pomodoro-timer.shortbreak:has(.paused-badge) .progress-fill,
  .pomodoro-timer.longbreak:has(.paused-badge) .progress-fill {
    opacity: 0.5;
    animation: pulse 1.5s ease-in-out infinite;
  }

  @keyframes pulse {
    0%, 100% {
      opacity: 0.5;
    }

    50% {
      opacity: 0.8;
    }
  }

  @media (max-width: 700px) {
    .pomodoro-timer {
      grid-template-columns: 1fr auto;
      grid-template-rows: auto auto auto;
    }

    .timer-display {
      font-size: 2rem;
      grid-row: 2;
      grid-column: 1 / -1;
    }

    .controls {
      grid-row: 3;
      grid-column: 1 / -1;
      justify-content: center;
    }
  }
</style>
