<script setup lang="ts">
import { ref } from 'vue'
import { useRouter, useRoute } from 'vue-router'
import { useAuthStore } from '@/stores/auth'

const auth = useAuthStore()
const router = useRouter()
const route = useRoute()

const email = ref('')
const password = ref('')
const busy = ref(false)
const error = ref<string | null>(null)

async function handleSubmit() {
  error.value = null
  busy.value = true
  try {
    await auth.login({ email: email.value.trim(), password: password.value })
    const redirect = (route.query.redirect as string) || '/tasks'
    router.push(redirect)
  } catch (e) {
    error.value = (e as Error).message || 'Неверный email или пароль'
  } finally {
    busy.value = false
  }
}
</script>

<template>
    <div class="auth-page">
        <form class="auth-card" @submit.prevent="handleSubmit">
            <h1>Вход в FocusBoard</h1>

            <label>
                Email
                <input v-model="email" type="email" required autocomplete="email" />
            </label>

            <label>
                Пароль
                <input v-model="password" type="password" required autocomplete="current-password" />
            </label>

            <p v-if="error" class="error">{{ error }}</p>

            <button type="submit" :disabled="busy">
                {{ busy ? '...' : 'Войти' }}
            </button>

            <p class="switch">
                Нет аккаунта?
                <RouterLink to="/register">Зарегистрироваться</RouterLink>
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
    }

    .auth-card {
        width: 100%;
        max-width: 380px;
        background: #fff;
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
        }
</style>