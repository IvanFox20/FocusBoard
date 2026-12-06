<script setup lang="ts">
import type { TagDto } from '@/types'

defineProps<{
  tag: Pick<TagDto, 'name' | 'color'>
  removable?: boolean
}>()

const emit = defineEmits<{ remove: [] }>()
</script>

<template>
  <span class="tag-chip"
        :style="{
      backgroundColor: tag.color + '20',
      color: tag.color,
      borderColor: tag.color + '50',
    }">
    <span class="dot" :style="{ backgroundColor: tag.color }" />
    {{ tag.name }}
    <button v-if="removable"
            type="button"
            class="remove"
            @click.stop="emit('remove')">
      ×
    </button>
  </span>
</template>

<style scoped>
  .tag-chip {
    display: inline-flex;
    align-items: center;
    gap: 0.375rem;
    padding: 0.125rem 0.5rem;
    border: 1px solid;
    border-radius: 999px;
    font-size: 0.75rem;
    font-weight: 500;
    white-space: nowrap;
  }

  .dot {
    width: 6px;
    height: 6px;
    border-radius: 50%;
    flex-shrink: 0;
  }

  .remove {
    border: none;
    background: none;
    color: inherit;
    cursor: pointer;
    font-size: 1rem;
    line-height: 1;
    padding: 0 0.125rem;
    opacity: 0.6;
  }

    .remove:hover {
      opacity: 1;
    }
</style>
