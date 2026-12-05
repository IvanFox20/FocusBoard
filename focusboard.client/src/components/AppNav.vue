<script setup lang="ts">
import { RouterLink } from 'vue-router'
import MiniTimer from '@/components/MiniTimer.vue'
</script>

<template>
  <nav class="app-nav">
    <RouterLink to="/tasks" class="brand">FocusBoard</RouterLink>
    <div class="nav-right">
      <MiniTimer />
      <div class="links">
        <RouterLink to="/tasks">Задачи</RouterLink>
        <RouterLink to="/projects">Проекты</RouterLink>
        <RouterLink to="/stats">Статистика</RouterLink>
        <RouterLink to="/settings">Настройки</RouterLink>
      </div>
    </div>
  </nav>
</template>

<style scoped>
  .app-nav {
    display: flex;
    align-items: center;
    justify-content: space-between;
    padding: 0.75rem 1.5rem;
    background: #1e293b;
    color: #f1f5f9;
  }

  .brand {
    font-weight: 600;
    font-size: 1.125rem;
    color: #f1f5f9;
    text-decoration: none;
  }

  .nav-right {
    display: flex;
    align-items: center;
    gap: 1rem;
  }

  .links {
    display: flex;
    gap: 0.75rem;
  }

    .links a {
      color: #cbd5e1;
      text-decoration: none;
      padding: 0.25rem 0.5rem;
      border-radius: 4px;
      font-size: 0.875rem;
    }

      .links a:hover {
        background: #334155;
      }

      .links a.router-link-active {
        background: #334155;
        color: #fff;
      }

  @media (max-width: 700px) {
    .links a {
      font-size: 0.8125rem;
      padding: 0.25rem 0.375rem;
    }
  }
</style>
