import axios, { type AxiosError } from 'axios'

export const api = axios.create({
  baseURL: '/api',
  headers: { 'Content-Type': 'application/json' },
  timeout: 10_000,
})

// Интерсептор: нормализация ошибок + retry для гонки старта F5
api.interceptors.response.use(
  (response) => response,
  async (error: AxiosError) => {
    const config = error.config as (typeof error.config & { __retryCount?: number }) | undefined
    const status = error.response?.status

    // Retry: backend не поднялся / прокси вернул HTML вместо JSON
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
    else if (status && status >= 500) error.message = 'Сервер временно недоступен'
    else if (isRetryable) error.message = 'Сервер не отвечает. Убедитесь, что API запущен.'

    return Promise.reject(error)
  },
)
