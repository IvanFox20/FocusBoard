<script setup lang="ts">
import type { TaskItemDto } from '@/types'
import { PRIORITY_LABELS, STATUS_LABELS } from '@/types'
import TagChip from '@/components/TagChip.vue'

defineProps<{
    task: TaskItemDto
}>()

const emit = defineEmits<{
    toggle: []
    delete: []
    focus: []
    edit: []
}>()

function formatTracked(seconds: number | undefined | null): string {
    if (!seconds || seconds <= 0) return '0 мин'
    if (seconds < 60) return `${seconds} сек`
    const m = Math.floor(seconds / 60)
    const s = seconds % 60
    return s === 0 ? `${m} мин` : `${m} мин ${s} сек`
}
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

      <div v-if="task.tags.length > 0" class="tags-row">
        <TagChip v-for="tag in task.tags" :key="tag.id" :tag="tag" />
      </div>

      <div class="meta">
        <span :class="['priority', task.priority.toLowerCase()]">
          {{ PRIORITY_LABELS[task.priority] }}
        </span>
        <span class="status-label">{{ STATUS_LABELS[task.status] }}</span>
        <span v-if="
              Number.isFinite(task.trackedSeconds) &&
              (task.trackedSeconds>
          0 || task.estimateMinutes)
          "
          class="tracked"
          :title="`Отслежено: ${formatTracked(task.trackedSeconds)}, оценка: ${task.estimateMinutes ?? '—'} мин`"
          >
          ⏱ {{ formatTracked(task.trackedSeconds) }}
          <template v-if="task.estimateMinutes">
            / {{ task.estimateMinutes }} мин
          </template>
        </span>
      </div>
    </div>
    <div class="actions">
      <button class="focus-btn" title="Запустить фокус" @click="emit('focus')">
        ▶
      </button>
      <button class="edit-btn" title="Редактировать" @click="emit('edit')">
        ✏️
      </button>
      <button class="delete" title="Удалить" @click="emit('delete')">🗑️</button>
    </div>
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

  .tags-row {
    display: flex;
    flex-wrap: wrap;
    gap: 0.375rem;
    margin-top: 0.375rem;
  }

  .meta {
    display: flex;
    gap: 0.5rem;
    margin-top: 0.375rem;
    font-size: 0.75rem;
    flex-wrap: wrap;
    align-items: center;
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

  .tracked {
    color: #64748b;
    font-variant-numeric: tabular-nums;
  }

  .actions {
    display: flex;
    gap: 0.25rem;
    flex-shrink: 0;
  }

  .focus-btn {
    padding: 0.25rem 0.5rem;
    border: 1px solid #e2e8f0;
    background: #ffffff;
    color: #16a34a;
    cursor: pointer;
    font-size: 0.875rem;
    border-radius: 4px;
  }

    .focus-btn:hover {
      background: #f0fdf4;
      border-color: #16a34a;
    }

  .edit-btn {
    padding: 0.25rem 0.5rem;
    border: 1px solid #e2e8f0;
    background: #ffffff;
    color: #6366f1;
    cursor: pointer;
    font-size: 0.875rem;
    border-radius: 4px;
  }

    .edit-btn:hover {
      background: #eef2ff;
      border-color: #6366f1;
    }

  .delete {
    padding: 0.25rem 0.5rem;
    border: none;
    background: transparent;
    cursor: pointer;
    font-size: 1rem;
  }

    .delete:hover {
      background: #f1f5f9;
      border-radius: 4px;
    }
</style>
