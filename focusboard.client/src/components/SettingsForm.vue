<script setup lang="ts">
import { ref, watch } from 'vue'
import {
    DEFAULT_BELL_VOLUME,
    playCompletionChime,
    unlockChime,
} from '@/audio/chime'
import type {
    SettingsDto,
    UpdateSettingsRequest,
    WeekStartDay,
} from '@/types'
import { WEEK_START_LABELS } from '@/types'

const props = defineProps<{
    initial: SettingsDto
    busy?: boolean
}>()

const emit = defineEmits<{
    submit: [payload: UpdateSettingsRequest]
}>()

const form = ref<UpdateSettingsRequest>({
    focusDurationMinutes: props.initial.focusDurationMinutes,
    shortBreakMinutes: props.initial.shortBreakMinutes,
    longBreakMinutes: props.initial.longBreakMinutes,
    sessionsBeforeLongBreak: props.initial.sessionsBeforeLongBreak,
    autoStartBreak: props.initial.autoStartBreak,
    autoStartNextFocus: props.initial.autoStartNextFocus,
    weekStartDay: props.initial.weekStartDay,
    showCat: props.initial.showCat,
    bellVolume: props.initial.bellVolume ?? DEFAULT_BELL_VOLUME,
})

watch(
    () => props.initial,
    (val) => {
      form.value = {
        focusDurationMinutes: val.focusDurationMinutes,
        shortBreakMinutes: val.shortBreakMinutes,
        longBreakMinutes: val.longBreakMinutes,
        sessionsBeforeLongBreak: val.sessionsBeforeLongBreak,
        autoStartBreak: val.autoStartBreak,
        autoStartNextFocus: val.autoStartNextFocus,
        weekStartDay: val.weekStartDay,
        showCat: val.showCat,
        bellVolume: val.bellVolume ?? DEFAULT_BELL_VOLUME,
      }
    },
)

function previewBell() {
    unlockChime()
    playCompletionChime(form.value.bellVolume)
}

function handleSubmit() {
    emit('submit', { ...form.value })
}
</script>

<template>
  <form class="settings-form" @submit.prevent="handleSubmit">
    <fieldset>
      <legend>Длительности</legend>

      <div class="field">
        <label for="focus-duration">Фокус (минуты)</label>
        <input id="focus-duration"
               v-model.number="form.focusDurationMinutes"
               type="number"
               min="1"
               max="180"
               :disabled="busy" />
      </div>

      <div class="field">
        <label for="short-break">Короткий перерыв (минуты)</label>
        <input id="short-break"
               v-model.number="form.shortBreakMinutes"
               type="number"
               min="1"
               max="60"
               :disabled="busy" />
      </div>

      <div class="field">
        <label for="long-break">Длинный перерыв (минуты)</label>
        <input id="long-break"
               v-model.number="form.longBreakMinutes"
               type="number"
               min="1"
               max="120"
               :disabled="busy" />
      </div>

      <div class="field">
        <label for="sessions-before-long">
          Фокусов до длинного перерыва
        </label>
        <input id="sessions-before-long"
               v-model.number="form.sessionsBeforeLongBreak"
               type="number"
               min="1"
               max="12"
               :disabled="busy" />
      </div>
    </fieldset>

    <fieldset>
      <legend>Автоматизация</legend>

      <label class="checkbox">
        <input v-model="form.autoStartBreak"
               type="checkbox"
               :disabled="busy" />
        Автоматически запускать перерыв после фокуса
      </label>

      <label class="checkbox">
        <input v-model="form.autoStartNextFocus"
               type="checkbox"
               :disabled="busy" />
        Автоматически запускать следующий фокус после перерыва
      </label>
    </fieldset>

    <fieldset>
      <legend>Звук</legend>

      <div class="field">
        <label for="bell-volume">Громкость колокольчика</label>
        <div class="volume-control">
          <input id="bell-volume"
                 v-model.number="form.bellVolume"
                 type="range"
                 min="0"
                 max="100"
                 step="1"
                 :disabled="busy" />
          <output for="bell-volume">{{ form.bellVolume }}%</output>
          <button type="button"
                  class="preview-button"
                  :disabled="busy || form.bellVolume === 0"
                  @click="previewBell">
            🔔 Проверить
          </button>
        </div>
      </div>

      <p class="sound-hint">
        Колокольчик звучит 3 секунды в конце фокуса и перерыва. 0 % — без звука.
      </p>
    </fieldset>

    <fieldset>
      <legend>Статистика</legend>

      <div class="field">
        <label for="week-start">Начало недели</label>
        <select id="week-start"
                v-model="form.weekStartDay"
                :disabled="busy"
                :title="WEEK_START_LABELS[form.weekStartDay as WeekStartDay]">
          <option v-for="(label, value) in WEEK_START_LABELS"
                  :key="value"
                  :value="value">
            {{ label }}
          </option>
        </select>
      </div>
    </fieldset>

    <fieldset>
      <legend>Внешний вид</legend>

      <label class="checkbox">
        <input v-model="form.showCat"
               type="checkbox"
               :disabled="busy" />
        Показывать кота в навбаре 🐈
      </label>
    </fieldset>

    <button type="submit" :disabled="busy">
      {{ busy ? '...' : 'Сохранить настройки' }}
    </button>
  </form>
</template>

<style scoped>
  .settings-form {
    display: flex;
    flex-direction: column;
    gap: 1.5rem;
    color-scheme: only light;
  }

  fieldset {
    border: 1px solid #e2e8f0;
    border-radius: 8px;
    padding: 1rem 1.25rem;
    display: flex;
    flex-direction: column;
    gap: 0.75rem;
    background: #ffffff;
  }

  legend {
    font-weight: 600;
    font-size: 0.875rem;
    padding: 0 0.5rem;
    color: #1e293b;
  }

  .field {
    display: flex;
    align-items: center;
    justify-content: space-between;
    gap: 1rem;
    flex-wrap: wrap;
  }

    .field label {
      font-size: 0.875rem;
      color: #334155;
      flex-shrink: 0;
    }

    .field input[type='number'],
    .field select {
      padding: 0.5rem 0.75rem;
      border: 1px solid #cbd5e1;
      border-radius: 4px;
      font-size: 0.875rem;
      font-family: inherit;
      color: #1e293b !important;
      background-color: #ffffff !important;
      -webkit-text-fill-color: #1e293b !important;
      color-scheme: only light;
    }

    .field input[type='number'] {
      width: 100px;
      text-align: right;
    }

    .field select {
      min-width: 180px;
      width: auto;
    }

      .field input[type='number']:focus,
      .field select:focus {
        outline: none;
        border-color: #6366f1;
        box-shadow: 0 0 0 3px rgba(99, 102, 241, 0.15);
      }

  .checkbox {
    display: flex;
    align-items: center;
    gap: 0.5rem;
    font-size: 0.875rem;
    color: #334155;
    cursor: pointer;
  }

    .checkbox input {
      width: 1rem;
      height: 1rem;
      cursor: pointer;
      flex-shrink: 0;
    }

  .volume-control {
    display: flex;
    align-items: center;
    gap: 0.75rem;
    flex-wrap: wrap;
  }

    .volume-control input[type='range'] {
      width: 180px;
      accent-color: #6366f1;
      cursor: pointer;
    }

    .volume-control output {
      min-width: 3.5ch;
      font-size: 0.875rem;
      color: #334155;
      font-variant-numeric: tabular-nums;
      text-align: right;
    }

  .preview-button {
    padding: 0.4rem 0.75rem;
    border: 1px solid #c7d2fe;
    border-radius: 4px;
    background: #eef2ff;
    color: #4f46e5;
    font-size: 0.8125rem;
    font-family: inherit;
    cursor: pointer;
  }

    .preview-button:hover:not(:disabled) {
      background: #e0e7ff;
    }

    .preview-button:disabled {
      opacity: 0.6;
      cursor: not-allowed;
    }

  .sound-hint {
    margin: 0;
    font-size: 0.75rem;
    color: #64748b;
  }

  button[type='submit'] {
    align-self: flex-start;
    padding: 0.625rem 1.25rem;
    border: none;
    border-radius: 4px;
    background: #6366f1;
    color: white;
    cursor: pointer;
    font-size: 0.875rem;
    font-family: inherit;
    font-weight: 500;
  }

    button[type='submit']:disabled {
      opacity: 0.6;
      cursor: not-allowed;
    }

  @media (max-width: 500px) {
    .field {
      flex-direction: column;
      align-items: flex-start;
    }

      .field select {
        width: 100%;
        min-width: 0;
      }

      .field input[type='number'] {
        width: 100%;
        text-align: left;
      }

    .volume-control {
      width: 100%;
    }

      .volume-control input[type='range'] {
        flex: 1;
        width: auto;
        min-width: 0;
      }
  }
</style>
