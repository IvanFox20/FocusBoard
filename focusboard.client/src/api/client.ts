import axios, { type AxiosError } from 'axios'

export const api = axios.create({
  baseURL: '/api',
  headers: { 'Content-Type': 'application/json' },
  timeout: 15_000,
})

// Подставляем Bearer-токен во все запросы.
api.interceptors.request.use((config) => {
  const token = localStorage.getItem('auth:token')
  if (token) {
    config.headers.Authorization = `Bearer ${token}`
  }
  return config
})

// 401 — токен недействителен: разлогиниваем и уводим на /login.
api.interceptors.response.use(
  (res) => res,
  async (error: AxiosError) => {
    const status = error.response?.status

    if (status === 401) {
      localStorage.removeItem('auth:token')
      localStorage.removeItem('auth:user')
      if (!window.location.pathname.startsWith('/login')) {
        window.location.href = '/login'
      }
      return Promise.reject(error)
    }

    // Повторяем временные сбои: сеть, ответы прокси 502/503/504 и битый JSON.
    const config = error.config as (typeof error.config & { __retryCount?: number }) | undefined
    const isRetryable =
      error.code === 'ERR_NETWORK' ||
      status === 502 || status === 503 || status === 504 ||
      error.message.includes('Unexpected token') ||
      error.message.includes('not valid JSON')

    if (config && isRetryable) {
      config.__retryCount = (config.__retryCount ?? 0) + 1
      if (config.__retryCount <= 3) {
        await new Promise((r) => setTimeout(r, 700))
        return api.request(config)
      }
    }

    const data = error.response?.data as { title?: string; error?: string } | undefined
    if (status === 400 && data?.error) error.message = data.error
    else if (status === 400 && data?.title) error.message = data.title
    else if (status === 404) error.message = 'Ресурс не найден'
    else if (status === 409) error.message = data?.error ?? 'Конфликт'
    else if (status && status >= 500) error.message = 'Сервер временно недоступен'
    else if (isRetryable) error.message = 'Сервер не отвечает.'

    return Promise.reject(error)
  },
)
