<script setup lang="ts">
import type { TaskItemDto } from '@/types'
import { PRIORITY_LABELS, STATUS_LABELS } from '@/types'

defineProps<{
  task: TaskItemDto
}>()

const emit = defineEmits<{
  toggle: []
  delete: []
}>()
</script>

<template>
  <li class="task-item" :class="{ done: task.status === 'Done' }">
    <input type="checkbox"
           :checked="task.status === 'Done'"
           @change="emit('toggle')" />
    <div class="body">
      <div class="title">{{ task.title }}</div>
      <div v-if="task.description" class="description">
        {{ task.description }}
      </div>
      <div class="meta">
        <span :class="['priority', task.priority.toLowerCase()]">
          {{ PRIORITY_LABELS[task.priority] }}
        </span>
        <span class="status-label">{{ STATUS_LABELS[task.status] }}</span>
        <span v-if="task.estimatePomodoros" class="estimate">
          🍅 {{ task.estimatePomodoros }}
        </span>
      </div>
    </div>
    <button class="delete" title="Удалить" @click="emit('delete')">🗑️</button>
  </li>
</template>

<style scoped>
  .task-item {
    display: flex;
    align-items: flex-start;
    gap: 0.75rem;
    padding: 0.75rem;
    border-bottom: 1px solid #e2e8f0;
  }

    .task-item.done .title {
      text-decoration: line-through;
      color: #94a3b8;
    }

    .task-item input[type='checkbox'] {
      margin-top: 0.25rem;
      width: 1.125rem;
      height: 1.125rem;
      cursor: pointer;
      flex-shrink: 0;
    }

  .body {
    flex: 1;
    min-width: 0;
  }

  .title {
    font-weight: 500;
    word-break: break-word;
  }

  .description {
    font-size: 0.875rem;
    color: #64748b;
    margin-top: 0.25rem;
    word-break: break-word;
  }

  .meta {
    display: flex;
    gap: 0.5rem;
    margin-top: 0.375rem;
    font-size: 0.75rem;
    flex-wrap: wrap;
  }

  .priority {
    padding: 0.125rem 0.5rem;
    border-radius: 999px;
    font-weight: 500;
  }

    .priority.low {
      background: #dcfce7;
      color: #166534;
    }

    .priority.medium {
      background: #fef3c7;
      color: #92400e;
    }

    .priority.high {
      background: #fee2e2;
      color: #991b1b;
    }

  .status-label {
    color: #64748b;
  }

  .estimate {
    color: #64748b;
  }

  .delete {
    padding: 0.25rem 0.5rem;
    border: none;
    background: transparent;
    cursor: pointer;
    font-size: 1rem;
    flex-shrink: 0;
  }

    .delete:hover {
      background: #f1f5f9;
      border-radius: 4px;
    }
</style>
