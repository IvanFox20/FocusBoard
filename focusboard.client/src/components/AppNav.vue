<script setup lang="ts">
import { RouterLink } from 'vue-router'
</script>

<template>
  <nav class="app-nav">
    <RouterLink to="/tasks" class="brand">FocusBoard</RouterLink>
    <div class="links">
      <RouterLink to="/tasks">Задачи</RouterLink>
      <RouterLink to="/projects">Проекты</RouterLink>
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

  .links {
    display: flex;
    gap: 1rem;
  }

    .links a {
      color: #cbd5e1;
      text-decoration: none;
      padding: 0.25rem 0.5rem;
      border-radius: 4px;
    }

      .links a:hover {
        background: #334155;
      }

      .links a.router-link-active {
        background: #334155;
        color: #fff;
      }
</style>
