<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue'
import { useProjectsStore } from '@/stores/projects'
import { useTasksStore } from '@/stores/tasks'
import { useSessionsStore } from '@/stores/sessions'
import TaskForm from '@/components/TaskForm.vue'
import TaskItem from '@/components/TaskItem.vue'
import PomodoroTimer from '@/components/PomodoroTimer.vue'
import type {
    TaskFormPayload,
    TaskItemDto,
    TaskItemStatus,
} from '@/types'
import { STATUS_LABELS, TASK_STATUSES } from '@/types'

const projectsStore = useProjectsStore()
const tasksStore = useTasksStore()
const sessionsStore = useSessionsStore()

const selectedProjectId = ref<number | null>(null)
const showCreateForm = ref(false)
const editingId = ref<number | null>(null)
const busy = ref(false)

const currentProject = computed(
    () => projectsStore.items.find((p) => p.id === selectedProjectId.value) ?? null,
)

onMounted(async () => {
    await projectsStore.fetchAll()
    const first = projectsStore.items[0]
    if (first) selectedProjectId.value = first.id
})

watch(selectedProjectId, async (id) => {
    if (id === null) return
    editingId.value = null
    showCreateForm.value = false
    tasksStore.setFilters(id, tasksStore.filterStatus)
    await tasksStore.fetchAll()
})

watch(
    () => tasksStore.filterStatus,
    async () => {
      if (selectedProjectId.value === null) return
      tasksStore.setFilters(selectedProjectId.value, tasksStore.filterStatus)
      await tasksStore.fetchAll()
    },
)

async function handleCreate(payload: TaskFormPayload) {
    if (!currentProject.value) return
    busy.value = true
    try {
      await tasksStore.create({
        ...payload,
        projectId: currentProject.value.id,
      })
      showCreateForm.value = false
      await projectsStore.fetchAll()
    } catch (e) {
      alert((e as Error).message)
    } finally {
      busy.value = false
    }
}

async function handleUpdate(taskId: number, payload: TaskFormPayload) {
    const task = tasksStore.items.find((t) => t.id === taskId)
    if (!task) return

    busy.value = true
    try {
      await tasksStore.update(taskId, {
        ...payload,
        status: task.status,
        sortOrder: task.sortOrder,
      })
      editingId.value = null
    } catch (e) {
      alert((e as Error).message)
    } finally {
      busy.value = false
    }
}

async function handleToggle(task: TaskItemDto) {
    try {
      await tasksStore.toggleStatus(task)
      await projectsStore.fetchAll()
    } catch (e) {
      alert((e as Error).message)
    }
}

async function handleDelete(id: number) {
    if (!confirm('Удалить задачу?')) return
    try {
      await tasksStore.remove(id)
      await projectsStore.fetchAll()
    } catch (e) {
      alert((e as Error).message)
    }
}

async function handleFocus(task: TaskItemDto) {
    if (sessionsStore.isRunning) {
      if (!confirm('Уже идёт сессия. Прервать и начать новую?')) return
      await sessionsStore.interrupt()
    }
    try {
      await sessionsStore.start(task.id, 'Focus')
    } catch (e) {
      alert((e as Error).message)
    }
}

async function handleStartFocusNoTask() {
    if (sessionsStore.isRunning) return
    try {
      await sessionsStore.start(null, 'Focus')
    } catch (e) {
      alert((e as Error).message)
    }
}

async function handleStartBreak(mode: 'ShortBreak' | 'LongBreak') {
    if (sessionsStore.isRunning) {
      if (!confirm('Уже идёт сессия. Прервать и начать перерыв?')) return
      await sessionsStore.interrupt()
    }
    try {
      await sessionsStore.start(null, mode)
      // Ручной Long break сбрасывает счётчик
      if (mode === 'LongBreak') sessionsStore.resetFocusCount()
    } catch (e) {
      alert((e as Error).message)
    }
}

function handleStatusFilterChange(e: Event) {
    const value = (e.target as HTMLSelectElement).value
    tasksStore.filterStatus = value === '' ? null : (value as TaskItemStatus)
}
</script>

<template>
  <div class="tasks-layout">
    <aside class="sidebar">
      <h2>Проекты</h2>
      <ul>
        <li v-for="project in projectsStore.items"
            :key="project.id"
            :class="{ active: selectedProjectId === project.id }"
            @click="selectedProjectId = project.id">
          <span class="color-dot" :style="{ backgroundColor: project.color }" />
          <span class="name">{{ project.name }}</span>
          <span class="count">{{ project.taskCount }}</span>
        </li>
      </ul>
      <p v-if="projectsStore.items.length === 0" class="hint">
        Нет проектов. Создайте на странице
        <RouterLink to="/projects">«Проекты»</RouterLink>.
      </p>
    </aside>

    <section class="content">
      <template v-if="currentProject">
        <PomodoroTimer />

        <header>
          <h1>{{ currentProject.name }}</h1>
          <div class="filters">
            <select :value="tasksStore.filterStatus ?? ''"
                    @change="handleStatusFilterChange">
              <option value="">Все статусы</option>
              <option v-for="s in TASK_STATUSES" :key="s" :value="s">
                {{ STATUS_LABELS[s] }}
              </option>
            </select>

            <template v-if="!sessionsStore.isRunning">
              <button class="secondary"
                      :disabled="busy || sessionsStore.starting"
                      @click="handleStartFocusNoTask">
                ▶ Фокус
              </button>
              <button class="break-short"
                      :disabled="busy || sessionsStore.starting"
                      @click="handleStartBreak('ShortBreak')">
                ☕ Короткий перерыв
              </button>
              <button class="break-long"
                      :disabled="busy || sessionsStore.starting"
                      @click="handleStartBreak('LongBreak')">
                🌴 Длинный перерыв
              </button>
            </template>

            <button class="primary"
                    :disabled="busy"
                    @click="
                showCreateForm = !showCreateForm;
                editingId = null
              ">
              {{ showCreateForm ? 'Отмена' : '+ Задача' }}
            </button>
          </div>
        </header>

        <TaskForm v-if="showCreateForm"
                  :project-id="currentProject.id"
                  submit-label="Добавить"
                  :busy="busy"
                  @submit="handleCreate"
                  @cancel="showCreateForm = false" />

        <p v-if="tasksStore.loading" class="status">Загрузка…</p>
        <p v-else-if="tasksStore.error" class="status error">
          {{ tasksStore.error }}
        </p>
        <p v-else-if="tasksStore.items.length === 0" class="status">
          Нет задач под текущим фильтром.
        </p>

        <ul v-else class="task-list">
          <template v-for="task in tasksStore.items" :key="task.id">
            <li v-if="editingId === task.id" class="task-edit-row">
              <TaskForm :initial="task"
                        :project-id="currentProject.id"
                        submit-label="Сохранить"
                        :busy="busy"
                        @submit="(p) => handleUpdate(task.id, p)"
                        @cancel="editingId = null" />
            </li>
            <TaskItem v-else
                      :task="task"
                      @toggle="handleToggle(task)"
                      @delete="handleDelete(task.id)"
                      @focus="handleFocus(task)"
                      @edit="editingId = task.id" />
          </template>
        </ul>
      </template>

      <p v-else class="status">Выберите проект слева.</p>
    </section>
  </div>
</template>

<style scoped>
  .tasks-layout {
    display: grid;
    grid-template-columns: 260px minmax(0, 1fr);
    width: 100%;
    height: 100%;
    min-height: 0;
  }

  .sidebar {
    background: #ffffff;
    border-right: 1px solid #e2e8f0;
    padding: 1rem;
    overflow-y: auto;
    display: flex;
    flex-direction: column;
    gap: 0.75rem;
  }

    .sidebar h2 {
      font-size: 0.6875rem;
      text-transform: uppercase;
      color: #64748b;
      margin: 0;
      letter-spacing: 0.05em;
      font-weight: 600;
    }

    .sidebar ul {
      list-style: none;
      padding: 0;
      margin: 0;
      display: flex;
      flex-direction: column;
      gap: 0.125rem;
    }

    .sidebar li {
      display: flex;
      align-items: center;
      gap: 0.5rem;
      padding: 0.5rem;
      border-radius: 4px;
      cursor: pointer;
      transition: background 0.15s;
    }

      .sidebar li:hover {
        background: #f1f5f9;
      }

      .sidebar li.active {
        background: #e0e7ff;
        font-weight: 500;
      }

  .color-dot {
    width: 0.75rem;
    height: 0.75rem;
    border-radius: 50%;
    flex-shrink: 0;
  }

  .sidebar .name {
    flex: 1;
    font-size: 0.875rem;
    overflow: hidden;
    text-overflow: ellipsis;
    white-space: nowrap;
  }

  .sidebar .count {
    font-size: 0.75rem;
    color: #64748b;
  }

  .sidebar .hint {
    font-size: 0.75rem;
    color: #94a3b8;
    margin: 0;
  }

  .content {
    padding: 1.5rem 2rem;
    overflow-y: auto;
    min-width: 0;
    display: flex;
    flex-direction: column;
  }

    .content header {
      display: flex;
      justify-content: space-between;
      align-items: center;
      margin-bottom: 1.5rem;
      gap: 1rem;
      flex-wrap: wrap;
    }

    .content h1 {
      margin: 0;
      font-size: 1.5rem;
    }

  .filters {
    display: flex;
    gap: 0.5rem;
    align-items: center;
  }

    .filters select {
      padding: 0.5rem 0.75rem;
      border: 1px solid #cbd5e1;
      border-radius: 4px;
      font-size: 0.875rem;
      color: #1e293b !important;
      background-color: #ffffff !important;
      -webkit-text-fill-color: #1e293b !important;
      color-scheme: only light;
    }

  .primary {
    padding: 0.5rem 1rem;
    border: none;
    border-radius: 4px;
    background: #6366f1;
    color: white;
    cursor: pointer;
    font-size: 0.875rem;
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

  .task-edit-row {
    padding: 0.5rem 0;
    list-style: none;
  }

  .task-list {
    list-style: none;
    padding: 0;
    margin: 0;
  }

  /* Кнопки перерыва */
  .secondary {
    padding: 0.5rem 0.875rem;
    border: 1px solid #16a34a;
    border-radius: 4px;
    background: #ffffff;
    color: #16a34a;
    cursor: pointer;
    font-size: 0.875rem;
    font-family: inherit;
  }

    .secondary:hover:not(:disabled) {
      background: #f0fdf4;
    }

    .secondary:disabled {
      opacity: 0.5;
      cursor: not-allowed;
    }

  .break-short {
    padding: 0.5rem 0.875rem;
    border: 1px solid #10b981;
    border-radius: 4px;
    background: #ffffff;
    color: #10b981;
    cursor: pointer;
    font-size: 0.875rem;
    font-family: inherit;
  }

    .break-short:hover:not(:disabled) {
      background: #f0fdf4;
    }

    .break-short:disabled {
      opacity: 0.5;
      cursor: not-allowed;
    }

  .break-long {
    padding: 0.5rem 0.875rem;
    border: 1px solid #3b82f6;
    border-radius: 4px;
    background: #ffffff;
    color: #3b82f6;
    cursor: pointer;
    font-size: 0.875rem;
    font-family: inherit;
  }

    .break-long:hover:not(:disabled) {
      background: #eff6ff;
    }

    .break-long:disabled {
      opacity: 0.5;
      cursor: not-allowed;
    }

  @media (max-width: 768px) {
    .tasks-layout {
      grid-template-columns: 1fr;
      grid-template-rows: auto 1fr;
    }

    .sidebar {
      border-right: none;
      border-bottom: 1px solid #e2e8f0;
      max-height: 200px;
    }
  }
</style>
