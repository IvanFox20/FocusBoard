<script setup lang="ts">
import { onMounted } from 'vue'
import { RouterView } from 'vue-router'
import AppNav from '@/components/AppNav.vue'
import { useSettingsStore } from '@/stores/settings'
import { useSessionsStore } from '@/stores/sessions'

onMounted(async () => {
    const settingsStore = useSettingsStore()
    const sessionsStore = useSessionsStore()
    await Promise.all([
      settingsStore.fetch().catch(() => {}),
      sessionsStore.fetchActive().catch(() => {}),
    ])
})
</script>

<template>
  <div class="app">
    <AppNav />
    <main class="page">
      <RouterView />
    </main>
  </div>
</template>

<style>
  *,
  *::before,
  *::after {
    box-sizing: border-box;
  }

  html {
    color-scheme: only light;
  }

  html,
  body {
    margin: 0;
    padding: 0;
    width: 100%;
    min-height: 100vh;
    font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, 'Helvetica Neue', Arial, sans-serif;
    font-size: 16px;
    line-height: 1.5;
    color: #1e293b;
    background: #f1f5f9;
    -webkit-font-smoothing: antialiased;
    -moz-osx-font-smoothing: grayscale;
  }

  #app {
    width: 100%;
    min-height: 100vh;
  }

  button {
    font-family: inherit;
  }

  a {
    color: #6366f1;
  }

  /* Каркас: nav сверху, страница — на всё остальное */
  .app {
    display: flex;
    flex-direction: column;
    min-height: 100vh;
    width: 100%;
  }

  .page {
    flex: 1;
    min-height: 0;
    width: 100%;
    display: flex;
    flex-direction: column;
  }

    .page > * {
      flex: 1;
      min-height: 0;
      width: 100%;
    }
</style>
