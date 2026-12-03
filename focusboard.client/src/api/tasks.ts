import { api } from './client'
import type { CreateTaskRequest, GetTasksRequest, TaskItemDto, UpdateTaskRequest } from '@/types'

export const tasksApi = {
  getAll: async (params: GetTasksRequest = {}): Promise<TaskItemDto[]> => {
    const { data } = await api.get<TaskItemDto[]>('/tasks', {
      params: {
        projectId: params.projectId ?? undefined,
        status: params.status ?? undefined,
      },
    })
    return data
  },
  create: async (payload: CreateTaskRequest): Promise<TaskItemDto> => {
    const { data } = await api.post<TaskItemDto>('/tasks', payload)
    return data
  },
  update: async (id: number, payload: UpdateTaskRequest): Promise<TaskItemDto> => {
    const { data } = await api.put<TaskItemDto>(`/tasks/${id}`, payload)
    return data
  },
  delete: async (id: number): Promise<void> => {
    await api.delete(`/tasks/${id}`)
  },
}
