import { api } from './client'
import type { GetStatsResponse, StatsPeriod } from '@/types'

export const statsApi = {
  get: async (period: StatsPeriod): Promise<GetStatsResponse> => {
    // Часовой пояс: new Date().getTimezoneOffset() возвращает минуты ПОЗАДИ UTC.
    // Для Москвы (UTC+3) → -180, значит инвертируем → +180.
    const tz = -new Date().getTimezoneOffset()
    const { data } = await api.get<GetStatsResponse>('/stats', {
      params: { period, tz },
    })
    return data
  },
}
