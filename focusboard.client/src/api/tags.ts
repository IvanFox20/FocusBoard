import { api } from './client'
import type {
  CreateTagRequest,
  TagDto,
  UpdateTagRequest,
} from '@/types'

export const tagsApi = {
  /** Теги, доступные в проекте: глобальные + привязанные к нему. Без projectId — только глобальные. */
  getAll: async (projectId?: number | null): Promise<TagDto[]> => {
    const { data } = await api.get<TagDto[]>('/tags', {
      params: { projectId: projectId ?? undefined },
    })
    return data
  },

  /** Все теги пользователя — для страницы управления. */
  getAllForManage: async (): Promise<TagDto[]> => {
    const { data } = await api.get<TagDto[]>('/tags', {
      params: { all: true },
    })
    return data
  },

  create: async (payload: CreateTagRequest): Promise<TagDto> => {
    const { data } = await api.post<TagDto>('/tags', payload)
    return data
  },

  update: async (id: number, payload: UpdateTagRequest): Promise<TagDto> => {
    const { data } = await api.put<TagDto>(`/tags/${id}`, payload)
    return data
  },

  delete: async (id: number): Promise<void> => {
    await api.delete(`/tags/${id}`)
  },
}
