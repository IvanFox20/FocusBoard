import { defineStore } from 'pinia'
import { ref } from 'vue'
import { settingsApi } from '@/api/settings'
import type { SettingsDto, UpdateSettingsRequest } from '@/types'

export const useSettingsStore = defineStore('settings', () => {
  const settings = ref<SettingsDto | null>(null)
  const loading = ref(false)
  const error = ref<string | null>(null)

  async function fetch() {
    loading.value = true
    error.value = null
    try {
      settings.value = await settingsApi.get()
    } catch (e) {
      error.value = (e as Error).message
    } finally {
      loading.value = false
    }
  }

  async function update(payload: UpdateSettingsRequest) {
    settings.value = await settingsApi.update(payload)
    return settings.value
  }

  function $reset() {
    settings.value = null
    loading.value = false
    error.value = null
  }

  return { settings, loading, error, fetch, update, $reset }
})
