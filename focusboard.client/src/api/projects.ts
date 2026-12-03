import { api } from './client'
import type {
  CreateProjectRequest, CreateProjectProjectDto,
  GetProjectsProjectDto,
  UpdateProjectRequest, UpdateProjectProjectDto,
} from '@/types'

export const projectsApi = {
  getAll: async (): Promise<GetProjectsProjectDto[]> => {
    const { data } = await api.get<GetProjectsProjectDto[]>('/projects')
    return data
  },
  create: async (payload: CreateProjectRequest): Promise<CreateProjectProjectDto> => {
    const { data } = await api.post<CreateProjectProjectDto>('/projects', payload)
    return data
  },
  update: async (id: number, payload: UpdateProjectRequest): Promise<UpdateProjectProjectDto> => {
    const { data } = await api.put<UpdateProjectProjectDto>(`/projects/${id}`, payload)
    return data
  },
  delete: async (id: number): Promise<void> => {
    await api.delete(`/projects/${id}`)
  },
}
