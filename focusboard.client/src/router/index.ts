import { createRouter, createWebHistory } from 'vue-router'
import { useAuthStore } from '@/stores/auth'
import ProjectsView from '@/views/ProjectsView.vue'
import TasksView from '@/views/TasksView.vue'
import TagsView from '@/views/TagsView.vue'
import StatsView from '@/views/StatsView.vue'
import SettingsView from '@/views/SettingsView.vue'
import LoginView from '@/views/LoginView.vue'
import RegisterView from '@/views/RegisterView.vue'
import NotFoundView from '@/views/NotFoundView.vue'

const router = createRouter({
  history: createWebHistory(import.meta.env.BASE_URL),
  routes: [
    { path: '/login', name: 'login', component: LoginView, meta: { public: true, guestOnly: true } },
    { path: '/register', name: 'register', component: RegisterView, meta: { public: true, guestOnly: true } },
    { path: '/', redirect: '/tasks' },
    { path: '/tasks', name: 'tasks', component: TasksView },
    { path: '/projects', name: 'projects', component: ProjectsView },
    { path: '/tags', name: 'tags', component: TagsView },
    { path: '/stats', name: 'stats', component: StatsView },
    { path: '/settings', name: 'settings', component: SettingsView },

    // 404: ловит всё, что не совпало с маршрутами выше.
    // Обязательно последним — vue-router берёт первый подходящий маршрут.
    { path: '/:pathMatch(.*)*', name: 'not-found', component: NotFoundView, meta: { public: true } },
  ],
})

router.beforeEach((to) => {
  const auth = useAuthStore()

  // Приватные страницы — только после входа
  if (!to.meta.public && !auth.isAuthenticated) {
    return { name: 'login', query: { redirect: to.fullPath } }
  }

  // Вход и регистрация авторизованному не нужны.
  // 404 сюда не попадает: она public, но не guestOnly — иначе
  // авторизованного пользователя с неизвестного адреса уводило бы на /tasks.
  if (to.meta.guestOnly && auth.isAuthenticated) {
    return { name: 'tasks' }
  }

  return true
})

export default router
