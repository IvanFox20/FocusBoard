<script setup lang="ts">
import { ref, watch } from 'vue'
import type { CreateProjectRequest } from '@/types'

const props = defineProps<{
    initial?: CreateProjectRequest
    submitLabel?: string
    busy?: boolean
}>()

const emit = defineEmits<{
    submit: [payload: CreateProjectRequest]
    cancel: []
}>()

const name = ref(props.initial?.name ?? '')
const color = ref(props.initial?.color ?? '#6366f1')
const localError = ref<string | null>(null)

watch(
    () => props.initial,
    (val) => {
      name.value = val?.name ?? ''
      color.value = val?.color ?? '#6366f1'
    },
)

function handleSubmit() {
    localError.value = null
    if (!name.value.trim()) {
      localError.value = 'Название обязательно'
      return
    }
    if (!/^#[0-9A-Fa-f]{6}$/.test(color.value)) {
      localError.value = 'Цвет должен быть в формате #RRGGBB'
      return
    }
    emit('submit', { name: name.value.trim(), color: color.value })
}
</script>

<template>
  <form class="project-form" @submit.prevent="handleSubmit">
    <div class="field name-field">
      <label for="project-name">Название проекта</label>
      <input id="project-name"
             name="name"
             v-model="name"
             type="text"
             placeholder="Например: Учёба"
             :disabled="busy" />
    </div>
    <div class="field color-field">
      <label for="project-color">Цвет</label>
      <input id="project-color"
             name="color"
             v-model="color"
             type="color"
             :disabled="busy" />
    </div>
    <div class="field actions">
      <button type="submit" :disabled="busy">
        {{ busy ? '...' : (submitLabel ?? 'Сохранить') }}
      </button>
      <button type="button" :disabled="busy" @click="emit('cancel')">
        Отмена
      </button>
    </div>
    <p v-if="localError" class="error">{{ localError }}</p>
  </form>
</template>

<style scoped>
  .project-form {
    display: flex;
    flex-direction: column;
    gap: 0.75rem;
    padding: 1rem 1.25rem;
    background: #ffffff;
    border: 1px solid #e2e8f0;
    border-radius: 8px;
    color-scheme: only light;
  }

  .field {
    display: flex;
    flex-direction: column;
    gap: 0.25rem;
  }

    .field label {
      font-size: 0.6875rem;
      font-weight: 600;
      color: #475569;
      text-transform: uppercase;
      letter-spacing: 0.05em;
    }

    .field input[type='text'] {
      width: 100%;
      padding: 0.5rem 0.75rem;
      border: 1px solid #cbd5e1;
      border-radius: 4px;
      font-size: 0.875rem;
      font-family: inherit;
      color: #1e293b !important;
      background-color: #ffffff !important;
      -webkit-text-fill-color: #1e293b !important;
      caret-color: #1e293b;
    }

      .field input[type='text']::placeholder {
        color: #94a3b8;
        -webkit-text-fill-color: #94a3b8;
      }

      .field input[type='text']:focus {
        outline: none;
        border-color: #6366f1;
        box-shadow: 0 0 0 3px rgba(99, 102, 241, 0.15);
      }

    .field input[type='color'] {
      width: 3rem;
      height: 2.5rem;
      padding: 0;
      border: 1px solid #cbd5e1;
      border-radius: 4px;
      cursor: pointer;
    }

    .field.actions {
      flex-direction: row;
      margin-top: 0.25rem;
    }

      .field.actions button {
        padding: 0.5rem 1rem;
        border: none;
        border-radius: 4px;
        background: #6366f1;
        color: white;
        cursor: pointer;
        font-size: 0.875rem;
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
</style>
