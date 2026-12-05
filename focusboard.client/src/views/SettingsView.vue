<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useSettingsStore } from '@/stores/settings'
import SettingsForm from '@/components/SettingsForm.vue'
import type { UpdateSettingsRequest } from '@/types'

const store = useSettingsStore()
const busy = ref(false)
const saved = ref(false)

onMounted(async () => {
  await store.fetch()
})

async function handleSubmit(payload: UpdateSettingsRequest) {
  busy.value = true
  saved.value = false
  try {
    await store.update(payload)
    saved.value = true
    setTimeout(() => (saved.value = false), 2000)
  } catch (e) {
    alert((e as Error).message)
  } finally {
    busy.value = false
  }
}
</script>

<template>
  <div class="settings-view">
    <div class="container">
      <header>
        <h1>Настройки Pomodoro</h1>
        <p class="hint">
          🍅 1 помидор = {{ store.settings?.focusDurationMinutes ?? 25 }} мин
        </p>
      </header>

      <p v-if="store.loading" class="status">Загрузка…</p>
      <p v-else-if="store.error" class="status error">{{ store.error }}</p>
      <p v-else-if="!store.settings" class="status">Не удалось загрузить.</p>

      <template v-else>
        <SettingsForm :initial="store.settings"
                      :busy="busy"
                      @submit="handleSubmit" />
        <p v-if="saved" class="saved-msg">✓ Настройки сохранены</p>
      </template>
    </div>
  </div>
</template>

<style scoped>
  .settings-view {
    width: 100%;
    height: 100%;
    overflow-y: auto;
  }

  .container {
    width: 100%;
    max-width: 700px;
    margin: 0 auto;
    padding: 1.5rem 2rem;
  }

  header {
    margin-bottom: 1.5rem;
  }

  h1 {
    margin: 0;
    font-size: 1.5rem;
  }

  .status {
    padding: 1rem;
    text-align: center;
    color: #64748b;
  }

    .status.error {
      color: #dc2626;
    }

  .saved-msg {
    margin-top: 1rem;
    color: #059669;
    font-size: 0.875rem;
    font-weight: 500;
  }

  .hint {
    color: #64748b;
    font-size: 0.875rem;
    margin: 0.25rem 0 0;
  }
</style>
