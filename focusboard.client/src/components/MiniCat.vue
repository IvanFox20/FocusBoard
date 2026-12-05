<script setup lang="ts">
import { computed } from 'vue'
import { useSessionsStore } from '@/stores/sessions'
import { useSettingsStore } from '@/stores/settings'

const sessionsStore = useSessionsStore()
const settingsStore = useSettingsStore()

const visible = computed(
    () => settingsStore.settings?.showCat !== false,
)

const isPaused = computed(() => sessionsStore.isPaused)

const state = computed(() => {
    const mode = sessionsStore.active?.mode
    if (!mode) return 'idle'
    if (mode === 'Focus') return 'focus'
    if (mode === 'ShortBreak') return 'short'
    return 'long'
})

// В фокусе — «идущая» сцена (даже если на паузе — просто замирает)
const isFocus = computed(() => state.value === 'focus')

// Крутится помидор только когда кот реально идёт
const isWalking = computed(() => isFocus.value && !isPaused.value)
</script>

<template>
  <div v-if="visible" class="cat-pen" aria-hidden="true">
    <div class="cat-wrapper"
         :class="[
        `state-${state}`,
        {
          walking: isFocus,
          paused: isPaused,
        },
      ]">
      <!-- ════════════════════════════════════════════════════════ -->
      <!-- IDLE: сидит и ждёт                                        -->
      <!-- ════════════════════════════════════════════════════════ -->
      <div v-if="state === 'idle'" class="scene scene-idle">
        <svg viewBox="0 0 60 28" class="cat-svg">
          <!-- хвост заканчивается в теле: конец (14,13) -->
          <path d="M 16 24 Q 6 24 4 16 Q 2 8 8 6 Q 12 7 14 13"
                fill="none"
                stroke="#ea580c"
                stroke-width="2.5"
                stroke-linecap="round"
                class="tail-idle" />
          <ellipse cx="26" cy="20" rx="14" ry="7" fill="#f59e0b" />
          <path d="M 18 15 Q 19 19 18 23"
                stroke="#ea580c"
                stroke-width="1.5"
                fill="none"
                stroke-linecap="round" />
          <path d="M 24 14 Q 25 19 24 23"
                stroke="#ea580c"
                stroke-width="1.5"
                fill="none"
                stroke-linecap="round" />
          <circle cx="42" cy="15" r="9" fill="#f59e0b" />
          <polygon points="36,8 37.5,2 40.5,7" fill="#f59e0b" />
          <polygon points="44,7 46,2 48,8" fill="#f59e0b" />
          <polygon points="37,7 38,4 39.5,7" fill="#fbbf24" />
          <polygon points="45,7 46.5,4 47.5,7" fill="#fbbf24" />
          <circle cx="45" cy="14" r="1.2" fill="#1e293b" />
          <circle cx="44.7" cy="13.7" r="0.4" fill="#ffffff" />
          <circle cx="48" cy="14" r="1.2" fill="#1e293b" />
          <circle cx="47.7" cy="13.7" r="0.4" fill="#ffffff" />
          <ellipse cx="50" cy="17" rx="1" ry="0.8" fill="#ec4899" />
        </svg>
      </div>

      <!-- ════════════════════════════════════════════════════════ -->
      <!-- FOCUS: толкает помидор (или стоит на паузе)              -->
      <!-- ════════════════════════════════════════════════════════ -->
      <div v-else-if="state === 'focus'" class="scene scene-focus">
        <div class="focus-inner">
          <svg viewBox="0 0 60 28" class="cat-svg">
            <!-- хвост заканчивается в теле: конец (14,11) -->
            <path d="M 12 22 Q 4 22 2 14 Q 0 6 8 4 Q 12 5 14 11"
                  fill="none"
                  stroke="#ea580c"
                  stroke-width="2.5"
                  stroke-linecap="round" />
            <rect x="14"
                  y="20"
                  width="3.5"
                  height="7"
                  rx="1.5"
                  fill="#c2410c"
                  class="leg-a" />
            <rect x="22"
                  y="20"
                  width="3.5"
                  height="7"
                  rx="1.5"
                  fill="#c2410c"
                  class="leg-b" />
            <ellipse cx="26" cy="18" rx="16" ry="8" fill="#f59e0b" />
            <path d="M 18 13 Q 19 18 18 23"
                  stroke="#ea580c"
                  stroke-width="1.5"
                  fill="none"
                  stroke-linecap="round" />
            <path d="M 24 12 Q 25 18 24 24"
                  stroke="#ea580c"
                  stroke-width="1.5"
                  fill="none"
                  stroke-linecap="round" />
            <rect x="34"
                  y="20"
                  width="3.5"
                  height="7"
                  rx="1.5"
                  fill="#c2410c"
                  class="leg-b" />
            <rect x="40"
                  y="20"
                  width="3.5"
                  height="7"
                  rx="1.5"
                  fill="#c2410c"
                  class="leg-a" />
            <circle cx="46" cy="14" r="9" fill="#f59e0b" />
            <polygon points="40,7 41.5,1 44.5,6" fill="#f59e0b" />
            <polygon points="48,6 50,1 52,7" fill="#f59e0b" />
            <polygon points="41.5,6 42.5,3 44,6" fill="#fbbf24" />
            <polygon points="49,6 50.5,3 51.5,6" fill="#fbbf24" />
            <circle cx="49" cy="13" r="1.2" fill="#1e293b" />
            <circle cx="48.7" cy="12.7" r="0.4" fill="#ffffff" />
            <ellipse cx="54" cy="16" rx="1" ry="0.8" fill="#ec4899" />
          </svg>

          <!-- Помидор: позиция переключается через animation,
               чтобы не переворачиваться вместе с котом -->
          <svg viewBox="0 0 16 16"
               class="tomato-svg"
               :class="{ spinning: isWalking }">
            <circle cx="8" cy="9" r="6" fill="#dc2626" />
            <circle cx="6" cy="7" r="1.5" fill="#f87171" opacity="0.5" />
            <path d="M 6 3 L 8 1 L 10 3 L 11 5 L 8 4.5 L 5 5 Z"
                  fill="#16a34a" />
            <line x1="8"
                  y1="1.5"
                  x2="8"
                  y2="3.5"
                  stroke="#15803d"
                  stroke-width="0.6" />
          </svg>
        </div>
      </div>

      <!-- ════════════════════════════════════════════════════════ -->
      <!-- SHORT BREAK: пьёт кофе                                    -->
      <!-- ════════════════════════════════════════════════════════ -->
      <div v-else-if="state === 'short'" class="scene scene-coffee">
        <svg viewBox="0 0 60 28" class="cat-svg">
          <path d="M 16 24 Q 6 24 4 16 Q 2 8 8 6 Q 12 7 14 13"
                fill="none"
                stroke="#ea580c"
                stroke-width="2.5"
                stroke-linecap="round"
                class="tail-idle" />
          <ellipse cx="26" cy="20" rx="14" ry="7" fill="#f59e0b" />
          <path d="M 18 15 Q 19 19 18 23"
                stroke="#ea580c"
                stroke-width="1.5"
                fill="none"
                stroke-linecap="round" />
          <path d="M 24 14 Q 25 19 24 23"
                stroke="#ea580c"
                stroke-width="1.5"
                fill="none"
                stroke-linecap="round" />
          <circle cx="42" cy="15" r="9" fill="#f59e0b" />
          <polygon points="36,8 37.5,2 40.5,7" fill="#f59e0b" />
          <polygon points="44,7 46,2 48,8" fill="#f59e0b" />
          <polygon points="37,7 38,4 39.5,7" fill="#fbbf24" />
          <polygon points="45,7 46.5,4 47.5,7" fill="#fbbf24" />
          <circle cx="45" cy="14" r="1.2" fill="#1e293b" />
          <circle cx="44.7" cy="13.7" r="0.4" fill="#ffffff" />
          <circle cx="48" cy="14" r="1.2" fill="#1e293b" />
          <circle cx="47.7" cy="13.7" r="0.4" fill="#ffffff" />
          <ellipse cx="50" cy="17" rx="1" ry="0.8" fill="#ec4899" />

          <g class="mug">
            <rect x="50"
                  y="19"
                  width="7"
                  height="5"
                  rx="1"
                  fill="#f1f5f9"
                  stroke="#94a3b8"
                  stroke-width="0.6" />
            <path d="M 57 20 Q 59 21 59 22 Q 59 23 57 23"
                  fill="none"
                  stroke="#94a3b8"
                  stroke-width="0.8" />
            <path d="M 52 17 Q 53 15 52 13"
                  fill="none"
                  stroke="#cbd5e1"
                  stroke-width="0.6"
                  stroke-linecap="round"
                  class="steam steam-1" />
            <path d="M 54 17 Q 55 15 54 13"
                  fill="none"
                  stroke="#cbd5e1"
                  stroke-width="0.6"
                  stroke-linecap="round"
                  class="steam steam-2" />
            <path d="M 56 17 Q 57 15 56 13"
                  fill="none"
                  stroke="#cbd5e1"
                  stroke-width="0.6"
                  stroke-linecap="round"
                  class="steam steam-3" />
          </g>
        </svg>
      </div>

      <!-- ════════════════════════════════════════════════════════ -->
      <!-- LONG BREAK: спит под пальмой                              -->
      <!-- ════════════════════════════════════════════════════════ -->
      <div v-else class="scene scene-sleep">
        <svg viewBox="0 0 70 32" class="cat-svg cat-wide">
          <rect x="58" y="6" width="2" height="20" fill="#78716c" />
          <path d="M 59 6 Q 52 2 50 8 Q 55 6 59 8" fill="#16a34a" />
          <path d="M 59 6 Q 66 2 68 8 Q 63 6 59 8" fill="#16a34a" />
          <path d="M 59 6 Q 55 -2 60 4 Q 60 6 59 8" fill="#22c55e" />
          <path d="M 59 6 Q 63 -2 58 4 Q 58 6 59 8" fill="#22c55e" />

          <ellipse cx="30" cy="24" rx="16" ry="6" fill="#f59e0b" />
          <path d="M 18 22 Q 19 26 18 28"
                stroke="#ea580c"
                stroke-width="1.5"
                fill="none"
                stroke-linecap="round" />
          <path d="M 24 21 Q 25 26 24 28"
                stroke="#ea580c"
                stroke-width="1.5"
                fill="none"
                stroke-linecap="round" />
          <circle cx="44" cy="22" r="7" fill="#f59e0b" />
          <polygon points="39,17 40,12 42.5,16" fill="#f59e0b" />
          <polygon points="45,16 47,12 49,17" fill="#f59e0b" />

          <path d="M 42 21 Q 43 22 44 21"
                stroke="#1e293b"
                stroke-width="1"
                fill="none"
                stroke-linecap="round" />
          <path d="M 46 21 Q 47 22 48 21"
                stroke="#1e293b"
                stroke-width="1"
                fill="none"
                stroke-linecap="round" />
          <ellipse cx="45" cy="24" rx="0.8" ry="0.6" fill="#ec4899" />

          <path d="M 14 26 Q 10 24 12 20 Q 14 18 16 20"
                fill="none"
                stroke="#ea580c"
                stroke-width="2.5"
                stroke-linecap="round" />
        </svg>

        <span class="zzz">Z</span>
        <span class="zzz zzz-2">Z</span>
        <span class="zzz zzz-3">z</span>
      </div>
    </div>
  </div>
</template>

<style scoped>
  /* ══════════════════════════════════════════════════════════════ */
  /* Контейнер                                                      */
  /* ══════════════════════════════════════════════════════════════ */

  .cat-pen {
    position: relative;
    width: 100%;
    height: 28px;
    pointer-events: none;
    overflow: hidden;
  }

  .cat-wrapper {
    position: absolute;
    bottom: 0;
    left: 50%;
    transform: translateX(-50%);
    width: 60px;
    height: 26px;
    transition: opacity 0.3s ease;
  }

    /* В фокусе — включаем walk-анимацию. На паузе — она замирает
   через animation-play-state: paused (см. ниже). */
    .cat-wrapper.walking {
      left: 0;
      transform: translateX(0);
      animation: walk 22s linear infinite alternate;
    }

  @keyframes walk {
    from {
      left: 4px;
    }

    to {
      left: calc(100% - 64px);
    }
  }

  /* Разворот кота синхронизирован с walk (22s × 2 = 44s) */
  .cat-wrapper.walking .cat-svg {
    animation: flip 44s step-end infinite;
    transform-origin: center;
  }

  @keyframes flip {
    0%, 49.99% {
      transform: scaleX(1);
    }

    50%, 100% {
      transform: scaleX(-1);
    }
  }

  /* ⏸ Пауза: замораживаем ВСЕ анимации в текущем кадре.
   Кот остаётся там же, где был, помидор — в той же позиции. */
  .cat-wrapper.paused,
  .cat-wrapper.paused * {
    animation-play-state: paused !important;
  }

  .cat-svg {
    display: block;
    width: 100%;
    height: 100%;
  }

    .cat-svg.cat-wide {
      width: 100%;
      height: 100%;
    }

  .scene {
    position: relative;
    width: 100%;
    height: 100%;
  }

  .focus-inner {
    position: relative;
    width: 100%;
    height: 100%;
  }

  /* ══════════════════════════════════════════════════════════════ */
  /* IDLE                                                           */
  /* ══════════════════════════════════════════════════════════════ */

  .scene-idle .cat-svg {
    animation: bob-slow 4s ease-in-out infinite;
  }

  @keyframes bob-slow {
    0%, 100% {
      transform: translateY(0);
    }

    50% {
      transform: translateY(-1px);
    }
  }

  .tail-idle {
    transform-origin: 10px 22px;
    animation: tail-sway 3s ease-in-out infinite alternate;
  }

  @keyframes tail-sway {
    from {
      transform: rotate(-4deg);
    }

    to {
      transform: rotate(4deg);
    }
  }

  /* ══════════════════════════════════════════════════════════════ */
  /* FOCUS                                                          */
  /* ══════════════════════════════════════════════════════════════ */

  .leg-a {
    animation: leg-tap 0.5s ease-in-out infinite;
  }

  .leg-b {
    animation: leg-tap 0.5s ease-in-out infinite;
    animation-delay: -0.25s;
  }

  @keyframes leg-tap {
    0%, 100% {
      transform: translateY(0);
    }

    50% {
      transform: translateY(-1.5px);
    }
  }

  /* Помидор: позиция переключается step-end синхронно с flip.
   0–22s (кот идёт вправо) — помидор справа (перед котом).
   22–44s (кот идёт влево) — помидор слева (тоже перед котом).
   Помидор не переворачивается (нет scaleX) — только двигается. */
  .tomato-svg {
    position: absolute;
    bottom: 0;
    width: 14px;
    height: 14px;
    animation: tomato-position 44s step-end infinite;
  }

  @keyframes tomato-position {
    0%, 49.99% {
      right: 0;
      left: auto;
    }

    50%, 100% {
      right: auto;
      left: 0;
    }
  }

  /* Вращение — только когда кот идёт (не на паузе) */
  .tomato-svg.spinning {
    animation: tomato-position 44s step-end infinite, tomato-spin 1.2s linear infinite;
  }

  @keyframes tomato-spin {
    from {
      transform: rotate(0deg);
    }

    to {
      transform: rotate(360deg);
    }
  }

  /* ══════════════════════════════════════════════════════════════ */
  /* SHORT BREAK                                                    */
  /* ══════════════════════════════════════════════════════════════ */

  .mug {
    transform-origin: 50px 20px;
    animation: sip 3s ease-in-out infinite;
  }

  @keyframes sip {
    0%, 40%, 100% {
      transform: rotate(0deg);
    }

    50%, 70% {
      transform: rotate(-8deg);
    }
  }

  .steam {
    opacity: 0;
  }

  .steam-1 {
    animation: steam 2s ease-out infinite;
  }

  .steam-2 {
    animation: steam 2s ease-out infinite 0.6s;
  }

  .steam-3 {
    animation: steam 2s ease-out infinite 1.2s;
  }

  @keyframes steam {
    0% {
      opacity: 0;
      transform: translateY(0);
    }

    30% {
      opacity: 0.7;
    }

    100% {
      opacity: 0;
      transform: translateY(-4px);
    }
  }

  /* ══════════════════════════════════════════════════════════════ */
  /* LONG BREAK                                                     */
  /* ══════════════════════════════════════════════════════════════ */

  .scene-sleep .cat-svg {
    animation: sleep-breathe 4s ease-in-out infinite;
  }

  @keyframes sleep-breathe {
    0%, 100% {
      transform: scale(1);
    }

    50% {
      transform: scale(1.03);
    }
  }

  .zzz {
    position: absolute;
    font-size: 10px;
    font-weight: 700;
    color: #6366f1;
    opacity: 0;
    top: 2px;
    right: 8px;
    animation: zzz-rise 3s ease-out infinite;
  }

  .zzz-2 {
    animation-delay: 1s;
    right: 4px;
    font-size: 9px;
  }

  .zzz-3 {
    animation-delay: 2s;
    right: 12px;
    font-size: 8px;
  }

  @keyframes zzz-rise {
    0% {
      opacity: 0;
      transform: translate(0, 4px);
    }

    30% {
      opacity: 0.9;
    }

    100% {
      opacity: 0;
      transform: translate(4px, -8px);
    }
  }
</style>
