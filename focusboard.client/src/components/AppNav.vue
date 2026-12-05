<script setup lang="ts">
import { RouterLink } from 'vue-router'
import MiniTimer from '@/components/MiniTimer.vue'
import MiniCat from '@/components/MiniCat.vue'
</script>

<template>
  <nav class="app-nav">
    <div class="nav-left">
      <RouterLink to="/tasks" class="brand">FocusBoard</RouterLink>
    </div>

    <div class="cat-zone">
      <MiniCat />
    </div>

    <div class="nav-right">
      <MiniTimer />
      <div class="links">
        <RouterLink to="/tasks">Задачи</RouterLink>
        <RouterLink to="/projects">Проекты</RouterLink>
        <RouterLink to="/tags">Теги</RouterLink>
        <RouterLink to="/stats">Статистика</RouterLink>
        <RouterLink to="/settings">Настройки</RouterLink>
      </div>
    </div>
  </nav>
</template>

<style scoped>
  .app-nav {
    display: grid;
    grid-template-columns: auto 1fr auto;
    align-items: center;
    gap: 1rem;
    padding: 0.75rem 1.5rem 1.25rem;
    background: #1e293b;
    color: #f1f5f9;
    overflow: hidden;
    position: relative;
  }

  .nav-left,
  .nav-right {
    position: relative;
    z-index: 2; /* выше кота */
    display: flex;
    align-items: center;
    gap: 1rem;
  }

  .brand {
    font-weight: 600;
    font-size: 1.125rem;
    color: #f1f5f9;
    text-decoration: none;
  }

  /* Зона кота — зажата между брендом и кнопками */
  .cat-zone {
    position: relative;
    height: 28px;
    min-width: 0; /* позволяет зоне сжиматься на узких экранах */
    z-index: 1;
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
      white-space: nowrap;
    }

      .links a:hover {
        background: #334155;
      }

      .links a.router-link-active {
        background: #334155;
        color: #fff;
      }

  @media (max-width: 900px) {
    .links a {
      font-size: 0.8125rem;
      padding: 0.25rem 0.375rem;
    }
  }

  @media (max-width: 700px) {
    /* На узких экранах кот прячется, чтобы не мешать кнопкам */
    .cat-zone {
      display: none;
    }
  }
</style>
