<script setup lang="ts">
import { computed } from 'vue'
import { RouterLink, useRoute, useRouter } from 'vue-router'
import { useAuthStore } from '@/stores/auth'

const route = useRoute()
const router = useRouter()
const auth = useAuthStore()

const isAuthed = computed(() => auth.isAuthenticated)

/**
 * Назад по истории, если она есть. Иначе кнопка «Назад» не сделала бы
 * ничего (страница открыта по прямой ссылке из новой вкладки).
 */
function goBack() {
  if (window.history.state?.back) {
    router.back()
  } else {
    router.push(isAuthed.value ? '/tasks' : '/login')
  }
}
</script>

<template>
  <div class="not-found">
    <div class="card">
      <p class="code">404</p>
      <h1>Страница не найдена</h1>

      <p class="text">
        По адресу <code>{{ route.fullPath }}</code> ничего нет.
        Возможно, ссылка устарела или в адресе опечатка.
      </p>

      <div class="actions">
        <RouterLink class="btn primary" :to="isAuthed ? '/tasks' : '/login'">
          {{ isAuthed ? 'К задачам' : 'Войти' }}
        </RouterLink>
        <button class="btn" type="button" @click="goBack">Назад</button>
      </div>
    </div>
  </div>
</template>

<style scoped>
  .not-found {
    min-height: 100%;
    display: grid;
    place-items: center;
    padding: 2rem 1rem;
  }

  .card {
    width: 100%;
    max-width: 520px;
    padding: 2.5rem 2rem;
    text-align: center;
    background: #fff;
    border: 1px solid #e2e8f0;
    border-radius: 12px;
  }

  .code {
    margin: 0;
    font-size: 4.5rem;
    font-weight: 800;
    line-height: 1;
    letter-spacing: -0.125rem;
    color: #6366f1;
  }

  h1 {
    margin: 0.75rem 0 0.5rem;
    font-size: 1.375rem;
  }

  .text {
    margin: 0 0 1.5rem;
    color: #64748b;
    font-size: 0.9375rem;
  }

    .text code {
      padding: 0.125rem 0.375rem;
      border-radius: 4px;
      background: #f1f5f9;
      color: #334155;
      font-size: 0.875rem;
      word-break: break-all;
    }

  .actions {
    display: flex;
    flex-wrap: wrap;
    justify-content: center;
    gap: 0.75rem;
  }

  .btn {
    padding: 0.625rem 1.25rem;
    border: 1px solid #cbd5e1;
    border-radius: 6px;
    background: #fff;
    color: #1e293b;
    font-family: inherit;
    font-size: 0.875rem;
    font-weight: 500;
    text-decoration: none;
    cursor: pointer;
  }

    .btn:hover {
      background: #f8fafc;
    }

    .btn.primary {
      border-color: #6366f1;
      background: #6366f1;
      color: #fff;
    }

      .btn.primary:hover {
        background: #4f46e5;
        border-color: #4f46e5;
      }
</style>
