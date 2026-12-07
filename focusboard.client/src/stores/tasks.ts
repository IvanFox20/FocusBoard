import { defineStore } from 'pinia'
import { ref } from 'vue'
import { tasksApi } from '@/api/tasks'
import type {
  CreateTaskRequest,
  TaskItemDto,
  TaskItemStatus,
  UpdateTaskRequest,
} from '@/types'

export const useTasksStore = defineStore('tasks', () => {
  const items = ref<TaskItemDto[]>([])
  const loading = ref(false)
  const error = ref<string | null>(null)

  const filterProjectId = ref<number | null>(null)
  const filterStatus = ref<TaskItemStatus | null>(null)

  async function fetchAll() {
    loading.value = true
    error.value = null
    try {
      items.value = await tasksApi.getAll({
        projectId: filterProjectId.value,
        status: filterStatus.value,
      })
    } catch (e) {
      error.value = (e as Error).message
    } finally {
      loading.value = false
    }
  }

  async function create(payload: CreateTaskRequest) {
    const created = await tasksApi.create(payload)
    const matchesFilter =
      (filterProjectId.value === null || filterProjectId.value === created.projectId) &&
      (filterStatus.value === null || filterStatus.value === created.status)
    if (matchesFilter) {
      items.value = [...items.value, created]
        .sort((a, b) => a.sortOrder - b.sortOrder)
    }
    return created
  }

  async function update(id: number, payload: UpdateTaskRequest) {
    const updated = await tasksApi.update(id, payload)
    const matchesFilter =
      (filterProjectId.value === null || filterProjectId.value === updated.projectId) &&
      (filterStatus.value === null || filterStatus.value === updated.status)
    items.value = matchesFilter
      ? items.value.map((t) => (t.id === id ? updated : t))
      : items.value.filter((t) => t.id !== id)
    return updated
  }

  async function remove(id: number) {
    await tasksApi.delete(id)
    items.value = items.value.filter((t) => t.id !== id)
  }

  async function toggleStatus(task: TaskItemDto) {
    const newStatus: TaskItemStatus = task.status === 'Done' ? 'Todo' : 'Done'
    return update(task.id, {
      title: task.title,
      description: task.description,
      priority: task.priority,
      status: newStatus,
      estimateMinutes: task.estimateMinutes,
      sortOrder: task.sortOrder,
      tagIds: task.tags.map((t) => t.id),
    })
  }

  function setFilters(projectId: number | null, status: TaskItemStatus | null) {
    filterProjectId.value = projectId
    filterStatus.value = status
  }

  function $reset() {
    items.value = []
    loading.value = false
    error.value = null
    filterProjectId.value = null
    filterStatus.value = null
  }

  return {
    items,
    loading,
    error,
    filterProjectId,
    filterStatus,
    fetchAll,
    create,
    update,
    remove,
    toggleStatus,
    setFilters,
    $reset,
  }
})
