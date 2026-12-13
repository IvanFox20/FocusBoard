<script setup lang="ts">
import { onMounted, watch } from 'vue'
import { RouterView } from 'vue-router'
import AppNav from '@/components/AppNav.vue'
import { installChimeUnlock } from '@/audio/chime'
import { useTimerTab } from '@/composables/useTimerTab'
import { useAuthStore } from '@/stores/auth'
import { useSettingsStore } from '@/stores/settings'
import { useSessionsStore } from '@/stores/sessions'
import { useProjectsStore } from '@/stores/projects'
import { useTasksStore } from '@/stores/tasks'
import { useTagsStore } from '@/stores/tags'
import { useStatsStore } from '@/stores/stats'

const auth = useAuthStore()
const settingsStore = useSettingsStore()
const sessionsStore = useSessionsStore()
const projectsStore = useProjectsStore()
const tasksStore = useTasksStore()
const tagsStore = useTagsStore()
const statsStore = useStatsStore()

// Звук и заголовок вкладки живут вне конкретной страницы.
installChimeUnlock()
useTimerTab()

/** Настройки и активная сессия нужны на любой странице. */
async function loadUserData() {
    if (!auth.isAuthenticated) return

    await Promise.all([
      settingsStore.fetch().catch(() => {}),
      sessionsStore.fetchActive().catch(() => {}),
    ])
}

onMounted(loadUserData)

// После логаута чистим сторы, чтобы следующий пользователь не увидел чужие данные.
watch(
    () => auth.isAuthenticated,
    async (isAuth) => {
      if (isAuth) {
        await loadUserData()
      } else {
        settingsStore.$reset()
        sessionsStore.$reset()
        projectsStore.$reset()
        tasksStore.$reset()
        tagsStore.$reset()
        statsStore.$reset()
      }
    },
)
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
    /* Страница всегда в светлой теме — браузер не перекрашивает input/select */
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

  body,
  #app {
    min-height: 100vh;
    width: 100%;
  }

  button {
    font-family: inherit;
  }

  a {
    color: #6366f1;
  }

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
