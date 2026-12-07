import { defineStore } from 'pinia'
import { ref } from 'vue'
import { statsApi } from '@/api/stats'
import type { GetStatsResponse, StatsPeriod } from '@/types'

export const useStatsStore = defineStore('stats', () => {
  const current = ref<GetStatsResponse | null>(null)
  const period = ref<StatsPeriod>('week')
  const loading = ref(false)
  const error = ref<string | null>(null)

  async function fetch(p?: StatsPeriod) {
    if (p) period.value = p
    loading.value = true
    error.value = null
    try {
      current.value = await statsApi.get(period.value)
    } catch (e) {
      error.value = (e as Error).message
    } finally {
      loading.value = false
    }
  }

  function $reset() {
    current.value = null
    period.value = 'week'
    loading.value = false
    error.value = null
  }

  return { current, period, loading, error, fetch, $reset }
})
