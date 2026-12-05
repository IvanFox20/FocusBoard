import { api } from './client'
import type {
  ActiveSessionDto,
  SessionDto,
  StartSessionRequest,
} from '@/types'

export const sessionsApi = {
  getActive: async (): Promise<ActiveSessionDto | null> => {
    const res = await api.get<ActiveSessionDto>('/sessions/active')
    if (res.status === 204) return null
    return res.data
  },

  start: async (payload: StartSessionRequest): Promise<SessionDto> => {
    const { data } = await api.post<SessionDto>('/sessions/start', payload)
    return data
  },

  complete: async (id: number): Promise<SessionDto> => {
    const { data } = await api.post<SessionDto>(`/sessions/${id}/complete`)
    return data
  },

  interrupt: async (id: number): Promise<SessionDto> => {
    const { data } = await api.post<SessionDto>(`/sessions/${id}/interrupt`)
    return data
  },

  pause: async (id: number): Promise<SessionDto> => {
    const { data } = await api.post<SessionDto>(`/sessions/${id}/pause`)
    return data
  },

  resume: async (id: number): Promise<SessionDto> => {
    const { data } = await api.post<SessionDto>(`/sessions/${id}/resume`)
    return data
  },

  skip: async (id: number): Promise<SessionDto> => {
    const { data } = await api.post<SessionDto>(`/sessions/${id}/skip`)
    return data
  },

  heartbeat: async (id: number): Promise<void> => {
    await api.post(`/sessions/${id}/heartbeat`)
  },
}
