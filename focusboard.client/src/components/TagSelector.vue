<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useTagsStore } from '@/stores/tags'
import type { TagDto } from '@/types'
import TagChip from './TagChip.vue'

const props = defineProps<{
  modelValue: number[]
  projectId: number
}>()

const emit = defineEmits<{
  'update:modelValue': [value: number[]]
}>()

const store = useTagsStore()
const open = ref(false)

onMounted(async () => {
  await store.fetch(props.projectId)
})

const selected = computed(() =>
  store.items.filter((t) => props.modelValue.includes(t.id)),
)

const available = computed(() =>
  store.items.filter((t) => !props.modelValue.includes(t.id)),
)

function toggle(tag: TagDto) {
  if (props.modelValue.includes(tag.id)) {
    emit(
      'update:modelValue',
      props.modelValue.filter((id) => id !== tag.id),
    )
  } else {
    emit('update:modelValue', [...props.modelValue, tag.id])
  }
}
</script>

<template>
  <div class="tag-selector">
    <div class="chips">
      <TagChip v-for="tag in selected"
               :key="tag.id"
               :tag="tag"
               removable
               @remove="toggle(tag)" />
      <button type="button" class="add-btn" @click="open = !open">
        {{ open ? '×' : '+ тег' }}
      </button>
    </div>

    <div v-if="open" class="dropdown">
      <p v-if="available.length === 0" class="empty">
        Нет доступных тегов. Создайте на странице «Теги».
      </p>
      <button v-for="tag in available"
              :key="tag.id"
              type="button"
              class="dropdown-item"
              @click="toggle(tag)">
        <span class="dot" :style="{ backgroundColor: tag.color }" />
        {{ tag.name }}
        <span v-if="tag.isGlobal" class="hint">глобальный</span>
      </button>
    </div>
  </div>
</template>

<style scoped>
  .tag-selector {
    position: relative;
    width: 100%;
  }

  .chips {
    display: flex;
    flex-wrap: wrap;
    gap: 0.375rem;
    align-items: center;
    min-height: 2rem;
  }

  .add-btn {
    padding: 0.125rem 0.625rem;
    border: 1px dashed #cbd5e1;
    background: transparent;
    border-radius: 999px;
    font-size: 0.75rem;
    color: #64748b;
    cursor: pointer;
    font-family: inherit;
  }

    .add-btn:hover {
      border-color: #6366f1;
      color: #6366f1;
    }

  .dropdown {
    position: absolute;
    top: 100%;
    left: 0;
    right: 0;
    margin-top: 0.25rem;
    background: #ffffff;
    border: 1px solid #e2e8f0;
    border-radius: 6px;
    box-shadow: 0 4px 12px rgba(0, 0, 0, 0.1);
    padding: 0.25rem;
    z-index: 20;
    max-height: 240px;
    overflow-y: auto;
  }

  .dropdown-item {
    display: flex;
    align-items: center;
    gap: 0.5rem;
    width: 100%;
    padding: 0.375rem 0.5rem;
    border: none;
    background: transparent;
    text-align: left;
    cursor: pointer;
    font-size: 0.875rem;
    border-radius: 4px;
    font-family: inherit;
  }

    .dropdown-item:hover {
      background: #f1f5f9;
    }

  .dot {
    width: 8px;
    height: 8px;
    border-radius: 50%;
    flex-shrink: 0;
  }

  .hint {
    margin-left: auto;
    font-size: 0.6875rem;
    color: #94a3b8;
  }

  .empty {
    padding: 0.5rem;
    color: #94a3b8;
    font-size: 0.8125rem;
    text-align: center;
    margin: 0;
  }
</style>
