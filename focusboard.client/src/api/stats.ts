import { api } from './client'
import type { GetStatsResponse, StatsPeriod } from '@/types'

export const statsApi = {
  get: async (period: StatsPeriod): Promise<GetStatsResponse> => {
    // getTimezoneOffset() отдаёт минуты со знаком минус для зон восточнее UTC
    // (Москва → -180), поэтому знак инвертируем.
    const tz = -new Date().getTimezoneOffset()
    const { data } = await api.get<GetStatsResponse>('/stats', {
      params: { period, tz },
    })
    return data
  },
}
