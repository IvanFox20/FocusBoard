<script setup lang="ts">
import { computed } from 'vue'
import { useSessionsStore } from '@/stores/sessions'
import { useTasksStore } from '@/stores/tasks'
import { SESSION_MODE_ICONS, SESSION_MODE_LABELS } from '@/types'

const sessionsStore = useSessionsStore()
const tasksStore = useTasksStore()

const activeTask = computed(() => {
  const id = sessionsStore.active?.taskItemId
  if (!id) return null
  return tasksStore.items.find((t) => t.id === id) ?? null
})

const modeClass = computed(() =>
  sessionsStore.active?.mode.toLowerCase() ?? '',
)

const finishing = computed(() => sessionsStore.finishing)
</script>

<template>
  <div v-if="sessionsStore.active"
       class="pomodoro-timer"
       :class="modeClass">
    <div class="timer-info">
      <div class="mode">
        {{ SESSION_MODE_ICONS[sessionsStore.active.mode] }}
        {{ SESSION_MODE_LABELS[sessionsStore.active.mode] }}
      </div>
      <div v-if="activeTask" class="task-title">
        {{ activeTask.title }}
      </div>
    </div>

    <div class="timer-display">
      {{ sessionsStore.formatTime(sessionsStore.remaining) }}
    </div>

    <div class="progress-bar">
      <div class="progress-fill"
           :style="{ width: `${sessionsStore.progress * 100}%` }" />
    </div>

    <button class="stop-button"
            :disabled="finishing"
            @click="sessionsStore.interrupt()">
      {{ finishing ? '...' : 'Прервать' }}
    </button>
  </div>
</template>

<style scoped>
  .pomodoro-timer {
    display: grid;
    grid-template-columns: 1fr auto 1fr;
    align-items: center;
    gap: 1.5rem;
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
  }

  .mode {
    font-size: 0.75rem;
    font-weight: 600;
    text-transform: uppercase;
    letter-spacing: 0.05em;
    color: #64748b;
  }

  .task-title {
    font-size: 0.875rem;
    font-weight: 500;
    color: #1e293b;
    overflow: hidden;
    text-overflow: ellipsis;
    white-space: nowrap;
  }

  .timer-display {
    font-size: 2.5rem;
    font-weight: 700;
    font-variant-numeric: tabular-nums;
    color: #1e293b;
    min-width: 4ch;
    text-align: center;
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

  .stop-button {
    justify-self: end;
    padding: 0.5rem 1rem;
    border: 1px solid #fecaca;
    border-radius: 4px;
    background: #fef2f2;
    color: #dc2626;
    cursor: pointer;
    font-size: 0.875rem;
    font-family: inherit;
  }

    .stop-button:hover:not(:disabled) {
      background: #fee2e2;
    }

    .stop-button:disabled {
      opacity: 0.6;
      cursor: not-allowed;
    }

  @media (max-width: 700px) {
    .pomodoro-timer {
      grid-template-columns: 1fr auto;
    }

    .timer-display {
      font-size: 2rem;
    }
  }
</style>
