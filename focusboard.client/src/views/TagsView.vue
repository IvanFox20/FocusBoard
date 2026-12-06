<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useTagsStore } from '@/stores/tags'
import { useProjectsStore } from '@/stores/projects'
import TagChip from '@/components/TagChip.vue'
import type { TagDto } from '@/types'

const store = useTagsStore()
const projectsStore = useProjectsStore()

// ── Create ─────────────────────────────────────────────────────
const creating = ref(false)
const newName = ref('')
const newColor = ref('#6366f1')
const newIsGlobal = ref(false)
const newProjectIds = ref<number[]>([])

// ── Edit ───────────────────────────────────────────────────────
const editingId = ref<number | null>(null)
const editingName = ref('')
const editingColor = ref('#6366f1')
const editingIsGlobal = ref(false)
const editingProjectIds = ref<number[]>([])

onMounted(async () => {
    await Promise.all([projectsStore.fetchAll(), store.fetchAllForManage()])
})

function toggleProject(list: number[], id: number): number[] {
    return list.includes(id) ? list.filter((x) => x !== id) : [...list, id]
}

async function handleCreate() {
    if (!newName.value.trim()) return
    try {
      await store.create({
        name: newName.value.trim(),
        color: newColor.value,
        isGlobal: newIsGlobal.value,
        projectIds: newIsGlobal.value ? [] : newProjectIds.value,
      })
      resetCreateForm()
    } catch (e) {
      alert((e as Error).message)
    }
}

function resetCreateForm() {
    creating.value = false
    newName.value = ''
    newIsGlobal.value = false
    newProjectIds.value = []
}

async function handleUpdate(tag: TagDto) {
    try {
      await store.update(tag.id, {
        name: editingName.value,
        color: editingColor.value,
        isGlobal: editingIsGlobal.value,
        projectIds: editingIsGlobal.value ? [] : editingProjectIds.value,
      })
      editingId.value = null
    } catch (e) {
      alert((e as Error).message)
    }
}

async function handleDelete(tag: TagDto) {
    if (!confirm(`Удалить тег «${tag.name}»?`)) return
    try {
      await store.remove(tag.id)
    } catch (e) {
      alert((e as Error).message)
    }
}

function startEdit(tag: TagDto) {
    editingId.value = tag.id
    editingName.value = tag.name
    editingColor.value = tag.color
    editingIsGlobal.value = tag.isGlobal
    editingProjectIds.value = [...tag.projectIds]
}

function scopeLabel(tag: TagDto): string {
    if (tag.isGlobal) return 'глобальный'
    if (tag.projectIds.length === 0) return 'нигде не доступен'
    return tag.projectIds
      .map(
        (id) =>
          projectsStore.items.find((p) => p.id === id)?.name ?? `#${id}`,
      )
      .join(', ')
}

function scopeClass(tag: TagDto): string {
    if (tag.isGlobal) return 'scope-global'
    if (tag.projectIds.length === 0) return 'scope-empty'
    return 'scope-projects'
}
</script>

<template>
  <div class="tags-view">
    <div class="container">
      <header>
        <h1>Теги</h1>
        <button class="primary" @click="creating = !creating">
          {{ creating ? 'Отмена' : '+ Новый тег' }}
        </button>
      </header>

      <!-- ── Create form ───────────────────────────────────── -->
      <div v-if="creating" class="edit-card">
        <div class="row">
          <input v-model="newName" placeholder="Название" />
          <input v-model="newColor" type="color" />
        </div>

        <label class="checkbox">
          <input v-model="newIsGlobal" type="checkbox" />
          Глобальный (доступен во всех проектах)
        </label>

        <div v-if="!newIsGlobal" class="row">
          <span class="hint">
            Проекты (если ничего не выбрано — тег нельзя выдать на задачу):
          </span>
          <div class="toggles">
            <button v-for="p in projectsStore.items"
                    :key="p.id"
                    type="button"
                    class="toggle"
                    :class="{ active: newProjectIds.includes(p.id) }"
                    @click="newProjectIds = toggleProject(newProjectIds, p.id)">
              {{ p.name }}
            </button>
          </div>
        </div>

        <div class="row">
          <button class="primary" @click="handleCreate">Создать</button>
        </div>
      </div>

      <p v-if="store.loading" class="status">Загрузка…</p>
      <p v-else-if="store.error" class="status error">{{ store.error }}</p>
      <p v-else-if="store.items.length === 0" class="status">Нет тегов.</p>

      <ul v-else class="tag-list">
        <li v-for="tag in store.items" :key="tag.id">
          <!-- ── Edit mode ───────────────────────────────── -->
          <template v-if="editingId === tag.id">
            <div class="row">
              <input v-model="editingName" placeholder="Название" />
              <input v-model="editingColor" type="color" />
            </div>

            <label class="checkbox">
              <input v-model="editingIsGlobal" type="checkbox" />
              Глобальный
            </label>

            <div v-if="!editingIsGlobal" class="row">
              <div class="toggles">
                <button v-for="p in projectsStore.items"
                        :key="p.id"
                        type="button"
                        class="toggle"
                        :class="{ active: editingProjectIds.includes(p.id) }"
                        @click="
                    editingProjectIds = toggleProject(editingProjectIds, p.id)
                  ">
                  {{ p.name }}
                </button>
              </div>
            </div>

            <div class="row">
              <button class="primary" @click="handleUpdate(tag)">
                Сохранить
              </button>
              <button @click="editingId = null">Отмена</button>
            </div>
          </template>

          <!-- ── Display mode ────────────────────────────── -->
          <template v-else>
            <TagChip :tag="tag" />
            <span class="scope" :class="scopeClass(tag)">
              {{ scopeLabel(tag) }}
            </span>
            <div class="actions">
              <button title="Редактировать" @click="startEdit(tag)">✏️</button>
              <button title="Удалить" @click="handleDelete(tag)">🗑️</button>
            </div>
          </template>
        </li>
      </ul>
    </div>
  </div>
</template>

<style scoped>
  .tags-view {
    width: 100%;
    height: 100%;
    overflow-y: auto;
  }

  .container {
    max-width: 900px;
    margin: 0 auto;
    padding: 1.5rem 2rem;
  }

  header {
    display: flex;
    justify-content: space-between;
    align-items: center;
    margin-bottom: 1.5rem;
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

  .status {
    padding: 1rem;
    text-align: center;
    color: #64748b;
  }

    .status.error {
      color: #dc2626;
    }

  .edit-card {
    display: flex;
    flex-direction: column;
    gap: 0.75rem;
    margin-bottom: 1rem;
    padding: 1rem 1.25rem;
    background: #f8fafc;
    border: 1px solid #e2e8f0;
    border-radius: 8px;
  }

  .row {
    display: flex;
    gap: 0.5rem;
    flex-wrap: wrap;
    align-items: center;
  }

    .row > input:not([type='color']) {
      flex: 1;
      min-width: 180px;
      padding: 0.5rem 0.75rem;
      border: 1px solid #cbd5e1;
      border-radius: 4px;
      font-size: 0.875rem;
      font-family: inherit;
      color: #1e293b;
      background: #ffffff;
    }

    .row > input[type='color'] {
      width: 2.5rem;
      height: 2.25rem;
      padding: 0;
      border: 1px solid #cbd5e1;
      border-radius: 4px;
      cursor: pointer;
    }

  .checkbox {
    display: flex;
    align-items: center;
    gap: 0.5rem;
    font-size: 0.875rem;
    color: #334155;
    cursor: pointer;
  }

    .checkbox input {
      width: 1rem;
      height: 1rem;
      cursor: pointer;
    }

  .hint {
    font-size: 0.75rem;
    color: #64748b;
    width: 100%;
  }

  .toggles {
    display: flex;
    flex-wrap: wrap;
    gap: 0.375rem;
  }

  .toggle {
    padding: 0.25rem 0.625rem;
    border: 1px solid #cbd5e1;
    background: #ffffff;
    border-radius: 999px;
    font-size: 0.75rem;
    cursor: pointer;
    color: #475569;
    font-family: inherit;
  }

    .toggle.active {
      background: #6366f1;
      color: #ffffff;
      border-color: #6366f1;
    }

  .tag-list {
    list-style: none;
    padding: 0;
    margin: 0;
  }

    .tag-list > li {
      display: flex;
      align-items: center;
      gap: 0.75rem;
      padding: 0.75rem;
      border-bottom: 1px solid #e2e8f0;
      flex-wrap: wrap;
    }

      .tag-list > li:has(.row) {
        flex-direction: column;
        align-items: stretch;
        padding: 0.75rem 1rem;
        background: #f8fafc;
      }

  .scope {
    font-size: 0.75rem;
    margin-left: auto;
  }

  .scope-global {
    color: #059669;
  }

  .scope-projects {
    color: #64748b;
  }

  .scope-empty {
    color: #dc2626;
    font-style: italic;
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

      .actions button:hover {
        background: #f1f5f9;
        border-radius: 4px;
      }
</style>
