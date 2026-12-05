<script setup lang="ts">
import { computed } from 'vue'
import { RouterLink } from 'vue-router'
import { useSessionsStore } from '@/stores/sessions'
import { SESSION_MODE_ICONS } from '@/types'

const sessionsStore = useSessionsStore()

// Блокируем все кнопки, пока идёт любая операция
const isBusy = computed(
    () =>
      sessionsStore.pausing ||
      sessionsStore.skipping ||
      sessionsStore.finishing,
)
</script>

<template>
  <div v-if="sessionsStore.active"
       class="mini-timer"
       :class="[
      sessionsStore.active.mode.toLowerCase(),
      { paused: sessionsStore.isPaused },
    ]">
    <RouterLink to="/tasks"
                class="info"
                :title="sessionsStore.active.mode">
      <span class="icon">
        {{ sessionsStore.isPaused ? '⏸' : SESSION_MODE_ICONS[sessionsStore.active.mode] }}
      </span>
      <span class="time">
        {{ sessionsStore.formatTime(sessionsStore.remaining) }}
      </span>
    </RouterLink>

    <div class="actions">
      <button v-if="!sessionsStore.isPaused"
              class="btn btn-pause"
              title="Пауза"
              :disabled="isBusy"
              @click="sessionsStore.pause()">
        ⏸
      </button>
      <button v-else
              class="btn btn-resume"
              title="Продолжить"
              :disabled="isBusy"
              @click="sessionsStore.resume()">
        ▶
      </button>

      <button class="btn btn-skip"
              title="Пропустить"
              :disabled="isBusy"
              @click="sessionsStore.skip()">
        ⏭
      </button>

      <button class="btn btn-stop"
              title="Прервать"
              :disabled="isBusy"
              @click="sessionsStore.interrupt()">
        ⏹
      </button>
    </div>
  </div>
</template>

<style scoped>
  .mini-timer {
    display: inline-flex;
    align-items: center;
    gap: 0.25rem;
    padding: 0.25rem 0.25rem 0.25rem 0.625rem;
    border-radius: 4px;
    background: rgba(255, 255, 255, 0.1);
    color: #f1f5f9;
    font-size: 0.875rem;
    font-variant-numeric: tabular-nums;
  }

    .mini-timer.focus {
      border-left: 3px solid #ef4444;
    }

    .mini-timer.shortbreak {
      border-left: 3px solid #10b981;
    }

    .mini-timer.longbreak {
      border-left: 3px solid #3b82f6;
    }

    .mini-timer.paused {
      opacity: 0.85;
    }

  .info {
    display: inline-flex;
    align-items: center;
    gap: 0.375rem;
    padding: 0.125rem 0.5rem 0.125rem 0;
    color: inherit;
    text-decoration: none;
    font-weight: 500;
  }

    .info:hover {
      opacity: 0.85;
    }

  .icon {
    font-size: 1rem;
  }

  .time {
    font-weight: 500;
  }

  .actions {
    display: inline-flex;
    align-items: center;
    gap: 2px;
  }

  .btn {
    display: inline-flex;
    align-items: center;
    justify-content: center;
    width: 26px;
    height: 26px;
    padding: 0;
    border: 1px solid transparent;
    border-radius: 3px;
    background: transparent;
    color: #f1f5f9;
    font-size: 0.75rem;
    line-height: 1;
    cursor: pointer;
    transition: background 0.15s, border-color 0.15s;
  }

    .btn:disabled {
      opacity: 0.4;
      cursor: not-allowed;
    }

  .btn-pause {
    color: #fcd34d;
  }

    .btn-pause:hover:not(:disabled) {
      background: rgba(252, 211, 77, 0.15);
    }

  .btn-resume {
    color: #86efac;
  }

    .btn-resume:hover:not(:disabled) {
      background: rgba(134, 239, 172, 0.15);
    }

  .btn-skip {
    color: #c7d2fe;
  }

    .btn-skip:hover:not(:disabled) {
      background: rgba(199, 210, 254, 0.15);
    }

  .btn-stop {
    color: #fca5a5;
  }

    .btn-stop:hover:not(:disabled) {
      background: rgba(252, 165, 165, 0.15);
    }
</style>
