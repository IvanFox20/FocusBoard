import { api } from './client'
import type {
  CreateTagRequest,
  TagDto,
  UpdateTagRequest,
} from '@/types'

export const tagsApi = {
  /**
   * Теги для выбора в задаче.
   * - projectId = X: глобальные + привязанные к X
   * - projectId = null/undefined: только глобальные
   */
  getAll: async (projectId?: number | null): Promise<TagDto[]> => {
    const { data } = await api.get<TagDto[]>('/tags', {
      params: { projectId: projectId ?? undefined },
    })
    return data
  },

  /**
   * Все теги без фильтра — для страницы управления.
   * Включает глобальные, проектные и «пустые».
   */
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
