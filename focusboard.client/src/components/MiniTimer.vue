<script setup lang="ts">
import { useSessionsStore } from '@/stores/sessions'
import { SESSION_MODE_ICONS } from '@/types'
import { RouterLink } from 'vue-router'

const sessionsStore = useSessionsStore()
</script>

<template>
  <RouterLink v-if="sessionsStore.active"
              to="/tasks"
              class="mini-timer"
              :class="[sessionsStore.active.mode.toLowerCase(), { paused: sessionsStore.isPaused }]"
              :title="sessionsStore.active.mode">
    <span class="icon">
      {{ sessionsStore.isPaused ? '⏸' : SESSION_MODE_ICONS[sessionsStore.active.mode] }}
    </span>
    <span class="time">
      {{ sessionsStore.formatTime(sessionsStore.remaining) }}
    </span>
  </RouterLink>
</template>

<style scoped>
  .mini-timer {
    display: inline-flex;
    align-items: center;
    gap: 0.375rem;
    padding: 0.25rem 0.625rem;
    border-radius: 4px;
    background: rgba(255, 255, 255, 0.1);
    color: #f1f5f9;
    text-decoration: none;
    font-size: 0.875rem;
    font-variant-numeric: tabular-nums;
    font-weight: 500;
    transition: background 0.15s;
  }

    .mini-timer:hover {
      background: rgba(255, 255, 255, 0.2);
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
      opacity: 0.7;
    }

  .icon {
    font-size: 1rem;
  }
</style>
