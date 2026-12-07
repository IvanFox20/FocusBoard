import { defineStore } from 'pinia'
import { ref } from 'vue'
import { projectsApi } from '@/api/projects'
import type {
  CreateProjectRequest,
  GetProjectsProjectDto,
  UpdateProjectRequest,
} from '@/types'

export const useProjectsStore = defineStore('projects', () => {
  const items = ref<GetProjectsProjectDto[]>([])
  const loading = ref(false)
  const error = ref<string | null>(null)

  async function fetchAll() {
    loading.value = true
    error.value = null
    try {
      items.value = await projectsApi.getAll()
    } catch (e) {
      error.value = (e as Error).message
    } finally {
      loading.value = false
    }
  }

  async function create(payload: CreateProjectRequest) {
    const created = await projectsApi.create(payload)
    items.value = [...items.value, { ...created, taskCount: 0 }]
      .sort((a, b) => a.name.localeCompare(b.name))
    return created
  }

  async function update(id: number, payload: UpdateProjectRequest) {
    const updated = await projectsApi.update(id, payload)
    items.value = items.value
      .map((p) => (p.id === id ? { ...p, ...updated } : p))
      .sort((a, b) => a.name.localeCompare(b.name))
    return updated
  }

  async function remove(id: number) {
    await projectsApi.delete(id)
    items.value = items.value.filter((p) => p.id !== id)
  }

  function $reset() {
    items.value = []
    loading.value = false
    error.value = null
  }

  return { items, loading, error, fetchAll, create, update, remove, $reset }
})
