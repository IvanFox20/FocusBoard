import { api } from './client'
import type { SettingsDto, UpdateSettingsRequest } from '@/types'

export const settingsApi = {
  get: async (): Promise<SettingsDto> => {
    const { data } = await api.get<SettingsDto>('/settings')
    return data
  },

  update: async (payload: UpdateSettingsRequest): Promise<SettingsDto> => {
    const { data } = await api.put<SettingsDto>('/settings', payload)
    return data
  },
}
