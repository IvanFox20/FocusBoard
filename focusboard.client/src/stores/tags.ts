import { defineStore } from 'pinia'
import { ref } from 'vue'
import { tagsApi } from '@/api/tags'
import type { CreateTagRequest, TagDto, UpdateTagRequest } from '@/types'

export const useTagsStore = defineStore('tags', () => {
  const items = ref<TagDto[]>([])
  const loading = ref(false)
  const error = ref<string | null>(null)

  /** Для TagSelector: глобальные теги + привязанные к проекту. */
  async function fetch(projectId: number | null = null) {
    loading.value = true
    error.value = null
    try {
      items.value = await tagsApi.getAll(projectId)
    } catch (e) {
      error.value = (e as Error).message
    } finally {
      loading.value = false
    }
  }

  /** Для страницы управления: все теги пользователя, без фильтра по проекту. */
  async function fetchAllForManage() {
    loading.value = true
    error.value = null
    try {
      items.value = await tagsApi.getAllForManage()
    } catch (e) {
      error.value = (e as Error).message
    } finally {
      loading.value = false
    }
  }

  async function create(payload: CreateTagRequest) {
    const created = await tagsApi.create(payload)
    items.value = [...items.value, created]
      .sort((a, b) => a.name.localeCompare(b.name))
    return created
  }

  async function update(id: number, payload: UpdateTagRequest) {
    const updated = await tagsApi.update(id, payload)
    items.value = items.value
      .map((t) => (t.id === id ? updated : t))
      .sort((a, b) => a.name.localeCompare(b.name))
    return updated
  }

  async function remove(id: number) {
    await tagsApi.delete(id)
    items.value = items.value.filter((t) => t.id !== id)
  }

  function $reset() {
    items.value = []
    loading.value = false
    error.value = null
  }

  return {
    items,
    loading,
    error,
    fetch,
    fetchAllForManage,
    create,
    update,
    remove,
    $reset,
  }
})
