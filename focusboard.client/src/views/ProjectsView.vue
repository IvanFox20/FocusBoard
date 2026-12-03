<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useProjectsStore } from '@/stores/projects'
import ProjectForm from '@/components/ProjectForm.vue'
import type { CreateProjectRequest, UpdateProjectRequest } from '@/types'

const store = useProjectsStore()
const showCreateForm = ref(false)
const editingId = ref<number | null>(null)
const busy = ref(false)

onMounted(async () => {
    await store.fetchAll()
})

async function handleCreate(payload: CreateProjectRequest) {
    busy.value = true
    try {
      await store.create(payload)
      showCreateForm.value = false
    } catch (e) {
      alert((e as Error).message)
    } finally {
      busy.value = false
    }
}

async function handleUpdate(id: number, payload: UpdateProjectRequest) {
    busy.value = true
    try {
      await store.update(id, payload)
      editingId.value = null
    } catch (e) {
      alert((e as Error).message)
    } finally {
      busy.value = false
    }
}

async function handleDelete(id: number, name: string) {
    if (!confirm(`Удалить проект «${name}» и все его задачи?`)) return
    busy.value = true
    try {
      await store.remove(id)
    } catch (e) {
      alert((e as Error).message)
    } finally {
      busy.value = false
    }
}
</script>

<template>
  <div class="projects-view">
    <div class="container">
      <header>
        <h1>Проекты</h1>
        <button class="primary"
                :disabled="busy"
                @click="showCreateForm = !showCreateForm">
          {{ showCreateForm ? 'Отмена' : '+ Новый проект' }}
        </button>
      </header>

      <ProjectForm v-if="showCreateForm"
                   submit-label="Создать"
                   :busy="busy"
                   @submit="handleCreate"
                   @cancel="showCreateForm = false" />

      <p v-if="store.loading" class="status">Загрузка…</p>
      <p v-else-if="store.error" class="status error">{{ store.error }}</p>
      <p v-else-if="store.items.length === 0" class="status">
        Нет проектов. Создайте первый.
      </p>

      <ul v-else class="project-list">
        <li v-for="project in store.items" :key="project.id">
          <template v-if="editingId === project.id">
            <ProjectForm :initial="{ name: project.name, color: project.color }"
                         submit-label="Сохранить"
                         :busy="busy"
                         @submit="(p) => handleUpdate(project.id, p)"
                         @cancel="editingId = null" />
          </template>
          <template v-else>
            <span class="color-dot" :style="{ backgroundColor: project.color }" />
            <span class="name">{{ project.name }}</span>
            <span class="count">{{ project.taskCount }} {{ pluralTasks(project.taskCount) }}</span>
            <div class="actions">
              <button title="Редактировать" :disabled="busy" @click="editingId = project.id">
                ✏️
              </button>
              <button title="Удалить" :disabled="busy" @click="handleDelete(project.id, project.name)">
                🗑️
              </button>
            </div>
          </template>
        </li>
      </ul>
    </div>
  </div>
</template>

<script lang="ts">
function pluralTasks(n: number): string {
    const mod10 = n % 10
    const mod100 = n % 100
    if (mod10 === 1 && mod100 !== 11) return 'задача'
    if (mod10 >= 2 && mod10 <= 4 && (mod100 < 12 || mod100 > 14)) return 'задачи'
    return 'задач'
}
</script>

<style scoped>
  .projects-view {
    width: 100%;
    height: 100%;
    overflow-y: auto;
  }

  .container {
    width: 100%;
    max-width: 1200px;
    margin: 0 auto;
    padding: 1.5rem 2rem;
  }

  header {
    display: flex;
    justify-content: space-between;
    align-items: center;
    margin-bottom: 1.5rem;
    gap: 1rem;
  }

  h1 {
    margin: 0;
    font-size: 1.5rem;
  }

  .primary {
    padding: 0.5rem 1rem;
    border: none;
    border-radius: 4px;
    background: #6366f1;
    color: white;
    cursor: pointer;
    font-family: inherit;
  }

    .primary:disabled {
      opacity: 0.6;
      cursor: not-allowed;
    }

  .status {
    padding: 1rem;
    text-align: center;
    color: #64748b;
  }

    .status.error {
      color: #dc2626;
    }

  .project-list {
    list-style: none;
    padding: 0;
    margin: 0;
    background: #ffffff;
    border: 1px solid #e2e8f0;
    border-radius: 8px;
  }

    .project-list > li {
      display: flex;
      align-items: center;
      gap: 0.75rem;
      padding: 0.75rem 1rem;
      border-bottom: 1px solid #e2e8f0;
    }

      .project-list > li:last-child {
        border-bottom: none;
      }

      .project-list > li:has(.project-form) {
        display: block;
        padding: 0;
        border: none;
      }

  .color-dot {
    width: 1rem;
    height: 1rem;
    border-radius: 50%;
    flex-shrink: 0;
  }

  .name {
    flex: 1;
    font-weight: 500;
  }

  .count {
    color: #64748b;
    font-size: 0.875rem;
  }

  .actions {
    display: flex;
    gap: 0.25rem;
  }

    .actions button {
      padding: 0.25rem 0.5rem;
      border: none;
      background: transparent;
      cursor: pointer;
      font-size: 1rem;
    }

      .actions button:hover:not(:disabled) {
        background: #f1f5f9;
        border-radius: 4px;
      }

      .actions button:disabled {
        opacity: 0.4;
        cursor: not-allowed;
      }
</style>
