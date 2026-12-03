<script setup lang="ts">
import { ref, watch } from 'vue'
import type { CreateTaskRequest, TaskItemDto, TaskItemPriority } from '@/types'
import { PRIORITY_LABELS, TASK_ITEM_PRIORITIES } from '@/types'

const props = defineProps<{
    initial?: TaskItemDto
    projectId: number
    busy?: boolean
}>()

const emit = defineEmits<{
    submit: [payload: CreateTaskRequest]
    cancel: []
}>()

const title = ref(props.initial?.title ?? '')
const description = ref(props.initial?.description ?? '')
const priority = ref<TaskItemPriority>(props.initial?.priority ?? 'Medium')
const estimate = ref<number | '' | null>(props.initial?.estimatePomodoros ?? null)
const localError = ref<string | null>(null)

watch(
    () => props.initial,
    (val) => {
      title.value = val?.title ?? ''
      description.value = val?.description ?? ''
      priority.value = val?.priority ?? 'Medium'
      estimate.value = val?.estimatePomodoros ?? null
    },
)

function handleSubmit() {
    localError.value = null
    if (!title.value.trim()) {
      localError.value = 'Название обязательно'
      return
    }
    let estimateValue: number | null = null
    if (estimate.value !== '' && estimate.value !== null) {
      const num = Number(estimate.value)
      if (!Number.isFinite(num) || num <= 0) {
        localError.value = 'Оценка должна быть больше нуля'
        return
      }
      estimateValue = num
    }
    emit('submit', {
      title: title.value.trim(),
      description: description.value.trim() || null,
      priority: priority.value,
      estimatePomodoros: estimateValue,
      projectId: props.projectId,
    })
}
</script>

<template>
  <form class="task-form" @submit.prevent="handleSubmit">
    <div class="row">
      <div class="field">
        <label for="task-title">Название задачи</label>
        <input id="task-title"
               name="title"
               v-model="title"
               type="text"
               placeholder="Что нужно сделать?"
               :disabled="busy" />
      </div>
      <div class="field">
        <label for="task-description">Описание</label>
        <input id="task-description"
               name="description"
               v-model="description"
               type="text"
               placeholder="Необязательно"
               :disabled="busy" />
      </div>
    </div>

    <div class="row">
      <div class="field">
        <label for="task-priority">Приоритет</label>
        <select id="task-priority" name="priority" v-model="priority" :disabled="busy">
          <option v-for="p in TASK_ITEM_PRIORITIES" :key="p" :value="p">
            {{ PRIORITY_LABELS[p] }}
          </option>
        </select>
      </div>
      <div class="field">
        <label for="task-estimate">Оценка (помидоры)</label>
        <input id="task-estimate"
               name="estimate"
               v-model.number="estimate"
               type="number"
               min="1"
               placeholder="🍅"
               :disabled="busy" />
      </div>
      <div class="field actions">
        <button type="submit" :disabled="busy">
          {{ busy ? '...' : 'Добавить' }}
        </button>
        <button type="button" :disabled="busy" @click="emit('cancel')">
          Отмена
        </button>
      </div>
    </div>

    <p v-if="localError" class="error">{{ localError }}</p>
  </form>
</template>

<style scoped>
  .task-form {
    display: flex;
    flex-direction: column;
    gap: 0.75rem;
    padding: 1rem 1.25rem;
    background: #f8fafc;
    border: 1px solid #e2e8f0;
    border-radius: 8px;
    margin-bottom: 1.5rem;
    /* Страница всегда в светлой теме */
    color-scheme: only light;
  }

  .row {
    display: flex;
    gap: 0.75rem;
    flex-wrap: wrap;
  }

  .field {
    display: flex;
    flex-direction: column;
    gap: 0.25rem;
    flex: 1;
    min-width: 160px;
  }

    .field label {
      font-size: 0.6875rem;
      font-weight: 600;
      color: #475569;
      text-transform: uppercase;
      letter-spacing: 0.05em;
    }

    /* Жёсткие стили для всех полей ввода */
    .field input,
    .field select {
      width: 100%;
      padding: 0.5rem 0.75rem;
      border: 1px solid #cbd5e1;
      border-radius: 4px;
      font-size: 0.875rem;
      font-family: inherit;
      min-width: 0;
      /* Побеждаем тёмную тему браузера и любые переопределения */
      color: #1e293b !important;
      background-color: #ffffff !important;
      -webkit-text-fill-color: #1e293b !important;
      caret-color: #1e293b;
      color-scheme: only light;
    }

      .field input::placeholder {
        color: #94a3b8;
        -webkit-text-fill-color: #94a3b8;
        opacity: 1;
      }

      .field input:focus,
      .field select:focus {
        outline: none;
        border-color: #6366f1;
        box-shadow: 0 0 0 3px rgba(99, 102, 241, 0.15);
      }

    .field.actions {
      flex-direction: row;
      align-items: flex-end;
      flex: 0 0 auto;
      min-width: auto;
    }

      .field.actions button {
        padding: 0.5rem 1rem;
        border: none;
        border-radius: 4px;
        background: #6366f1;
        color: white;
        cursor: pointer;
        font-size: 0.875rem;
        white-space: nowrap;
        font-family: inherit;
      }

        .field.actions button:disabled {
          opacity: 0.6;
          cursor: not-allowed;
        }

        .field.actions button[type='button'] {
          background: #e2e8f0;
          color: #334155;
        }

  .error {
    color: #dc2626;
    margin: 0;
    font-size: 0.8125rem;
  }

  @media (max-width: 700px) {
    .row {
      flex-direction: column;
    }

    .field.actions {
      flex-direction: row;
    }
  }
</style>
