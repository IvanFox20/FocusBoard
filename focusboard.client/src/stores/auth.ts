import { defineStore } from 'pinia'
import { computed, ref } from 'vue'
import { authApi } from '@/api/auth'
import type {
  AuthResponse,
  AuthUser,
  LoginRequest,
  RegisterRequest,
} from '@/types'

const TOKEN_KEY = 'auth:token'
const USER_KEY = 'auth:user'

function loadUserFromStorage(): AuthUser | null {
  const raw = localStorage.getItem(USER_KEY)
  if (!raw) return null
  try {
    return JSON.parse(raw) as AuthUser
  } catch {
    return null
  }
}

export const useAuthStore = defineStore('auth', () => {
  const token = ref<string | null>(localStorage.getItem(TOKEN_KEY))
  const user = ref<AuthUser | null>(loadUserFromStorage())

  const isAuthenticated = computed(() => !!token.value)

  function setSession(res: AuthResponse) {
    token.value = res.token
    user.value = { id: res.userId, email: res.email }
    localStorage.setItem(TOKEN_KEY, res.token)
    localStorage.setItem(USER_KEY, JSON.stringify(user.value))
  }

  async function login(payload: LoginRequest) {
    const res = await authApi.login(payload)
    setSession(res)
  }

  async function register(payload: RegisterRequest) {
    const res = await authApi.register(payload)
    setSession(res)
  }

  function logout() {
    token.value = null
    user.value = null
    localStorage.removeItem(TOKEN_KEY)
    localStorage.removeItem(USER_KEY)
  }

  /** Сброс на случай прямого вызова (обычно используется logout). */
  function $reset() {
    token.value = null
    user.value = null
    localStorage.removeItem(TOKEN_KEY)
    localStorage.removeItem(USER_KEY)
  }

  return {
    token,
    user,
    isAuthenticated,
    login,
    register,
    logout,
    $reset,
  }
})
