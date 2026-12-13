import { computed, watch } from 'vue'
import { useSessionsStore } from '@/stores/sessions'
import { SESSION_MODE_ICONS, type SessionMode } from '@/types'

const APP_NAME = 'FocusBoard'

const MODE_ICONS: Record<SessionMode, string> = {
  Focus: 'icons/focus.svg',
  ShortBreak: 'icons/short-break.svg',
  LongBreak: 'icons/long-break.svg',
}

const PAUSED_ICON = 'icons/paused.svg'
const IDLE_ICON = 'icons/idle.svg'

const base = import.meta.env.BASE_URL.endsWith('/')
  ? import.meta.env.BASE_URL
  : `${import.meta.env.BASE_URL}/`

function iconUrl(path: string): string {
  return `${base}${path}`
}

function applyTitle(title: string): void {
  if (typeof document === 'undefined') return
  if (document.title !== title) document.title = title
}

function applyFavicon(href: string): void {
  if (typeof document === 'undefined') return

  const previous = document.querySelector<HTMLLinkElement>('link#favicon')
  if (previous?.getAttribute('href') === href) return

  // Firefox не подхватывает смену href у существующей ссылки — пересоздаём её.
  previous?.remove()

  const link = document.createElement('link')
  link.id = 'favicon'
  link.rel = 'icon'
  link.type = 'image/svg+xml'
  link.href = href
  document.head.appendChild(link)
}

/**
 * Держит заголовок вкладки и favicon в актуальном состоянии:
 * иконка и подпись отражают режим и паузу, в заголовке — оставшееся время.
 */
export function useTimerTab(): void {
  const sessions = useSessionsStore()

  const title = computed(() => {
    if (!sessions.active) return APP_NAME

    const time = sessions.formatTime(sessions.remaining)
    if (sessions.isPaused) return `⏸ ${time} — ${APP_NAME}`

    return `${SESSION_MODE_ICONS[sessions.active.mode]} ${time} — ${APP_NAME}`
  })

  const favicon = computed(() => {
    if (!sessions.active) return iconUrl(IDLE_ICON)
    if (sessions.isPaused) return iconUrl(PAUSED_ICON)
    return iconUrl(MODE_ICONS[sessions.active.mode])
  })

  watch(title, applyTitle, { immediate: true })
  watch(favicon, applyFavicon, { immediate: true })
}
