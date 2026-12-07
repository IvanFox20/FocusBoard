<script setup lang="ts">
import { ref } from 'vue'
import { useRouter, useRoute } from 'vue-router'
import { useAuthStore } from '@/stores/auth'

const auth = useAuthStore()
const router = useRouter()
const route = useRoute()

const email = ref('')
const password = ref('')
const confirm = ref('')
const busy = ref(false)
const error = ref<string | null>(null)

async function handleSubmit() {
  error.value = null

  if (!email.value.trim()) {
    error.value = 'Email обязателен'
    return
  }
  if (password.value.length < 8) {
    error.value = 'Пароль должен быть не короче 8 символов'
    return
  }
  if (password.value !== confirm.value) {
    error.value = 'Пароли не совпадают'
    return
  }

  busy.value = true
  try {
    await auth.register({
      email: email.value.trim().toLowerCase(),
      password: password.value,
    })
    const redirect = (route.query.redirect as string) || '/tasks'
    router.push(redirect)
  } catch (e) {
    error.value = (e as Error).message || 'Не удалось зарегистрироваться'
  } finally {
    busy.value = false
  }
}
</script>

<template>
  <div class="auth-page">
    <form class="auth-card" @submit.prevent="handleSubmit">
      <h1>Регистрация в FocusBoard</h1>

      <label>
        Email
        <input v-model="email"
               type="email"
               required
               autocomplete="email"
               placeholder="you@example.com"
               :disabled="busy" />
      </label>

      <label>
        Пароль
        <input v-model="password"
               type="password"
               required
               minlength="8"
               autocomplete="new-password"
               placeholder="Минимум 8 символов"
               :disabled="busy" />
      </label>

      <label>
        Повторите пароль
        <input v-model="confirm"
               type="password"
               required
               autocomplete="new-password"
               placeholder="Ещё раз"
               :disabled="busy" />
      </label>

      <p v-if="error" class="error">{{ error }}</p>

      <button type="submit" :disabled="busy">
        {{ busy ? '...' : 'Зарегистрироваться' }}
      </button>

      <p class="switch">
        Уже есть аккаунт?
        <RouterLink to="/login">Войти</RouterLink>
      </p>
    </form>
  </div>
</template>

<style scoped>
  .auth-page {
    min-height: 100vh;
    display: flex;
    align-items: center;
    justify-content: center;
    background: #f1f5f9;
    padding: 1.5rem;
  }

  .auth-card {
    width: 100%;
    max-width: 380px;
    background: #ffffff;
    padding: 2rem;
    border-radius: 8px;
    border: 1px solid #e2e8f0;
    display: flex;
    flex-direction: column;
    gap: 1rem;
    color-scheme: only light;
  }

  h1 {
    margin: 0 0 0.5rem;
    font-size: 1.25rem;
    color: #1e293b;
  }

  label {
    display: flex;
    flex-direction: column;
    gap: 0.25rem;
    font-size: 0.8125rem;
    color: #475569;
  }

  input {
    padding: 0.5rem 0.75rem;
    border: 1px solid #cbd5e1;
    border-radius: 4px;
    font-size: 0.875rem;
    font-family: inherit;
    color: #1e293b !important;
    background-color: #ffffff !important;
    -webkit-text-fill-color: #1e293b !important;
    caret-color: #1e293b;
  }

    input::placeholder {
      color: #94a3b8;
      -webkit-text-fill-color: #94a3b8;
    }

    input:focus {
      outline: none;
      border-color: #6366f1;
      box-shadow: 0 0 0 3px rgba(99, 102, 241, 0.15);
    }

  button {
    padding: 0.625rem 1rem;
    border: none;
    border-radius: 4px;
    background: #6366f1;
    color: white;
    cursor: pointer;
    font-size: 0.875rem;
    font-family: inherit;
    font-weight: 500;
  }

    button:disabled {
      opacity: 0.6;
      cursor: not-allowed;
    }

  .error {
    color: #dc2626;
    margin: 0;
    font-size: 0.8125rem;
  }

  .switch {
    font-size: 0.8125rem;
    color: #64748b;
    margin: 0;
    text-align: center;
  }

    .switch a {
      color: #6366f1;
      text-decoration: none;
    }

      .switch a:hover {
        text-decoration: underline;
      }
</style>
