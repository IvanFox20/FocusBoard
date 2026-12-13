/**
 * Колокольчик завершения сессии.
 *
 * Синтезируется через Web Audio API, поэтому не требует аудиофайлов:
 * три мягких удара, общая длительность — ровно 3 секунды.
 */

export const CHIME_DURATION_SECONDS = 3
export const DEFAULT_BELL_VOLUME = 60

const BASE_FREQUENCY = 880
const STRIKE_OFFSETS = [0, 1, 2]

interface Partial {
  ratio: number
  gain: number
  decay: number
}

/** Обертоны колокола: чем выше частота, тем быстрее затухает. */
const PARTIALS: Partial[] = [
  { ratio: 1, gain: 0.55, decay: 1.75 },
  { ratio: 2, gain: 0.22, decay: 1.25 },
  { ratio: 2.76, gain: 0.14, decay: 0.95 },
  { ratio: 4.07, gain: 0.08, decay: 0.6 },
  { ratio: 5.43, gain: 0.05, decay: 0.4 },
]

interface ActiveChime {
  master: GainNode
  oscillators: OscillatorNode[]
}

let audioContext: AudioContext | null = null
let activeChime: ActiveChime | null = null
let unlockInstalled = false

function createAudioContext(): AudioContext | null {
  if (typeof window === 'undefined') return null

  const Constructor =
    window.AudioContext ??
    (window as Window & { webkitAudioContext?: typeof AudioContext })
      .webkitAudioContext

  return Constructor ? new Constructor() : null
}

function getAudioContext(): AudioContext | null {
  if (!audioContext) audioContext = createAudioContext()
  return audioContext
}

/** Создаёт или возобновляет AudioContext внутри жеста пользователя. */
export function unlockChime(): void {
  const ctx = getAudioContext()
  if (!ctx) return

  if (ctx.state === 'suspended') {
    void ctx.resume().catch(() => {})
  }
}

/**
 * Подписывается на первое взаимодействие со страницей.
 * Без жеста браузер не разрешает воспроизведение звука.
 */
export function installChimeUnlock(): void {
  if (unlockInstalled || typeof document === 'undefined') return
  unlockInstalled = true

  const handleFirstGesture = () => {
    unlockChime()
    document.removeEventListener('pointerdown', handleFirstGesture, true)
    document.removeEventListener('keydown', handleFirstGesture, true)
  }

  document.addEventListener('pointerdown', handleFirstGesture, true)
  document.addEventListener('keydown', handleFirstGesture, true)
}

function clampVolume(volume: number): number {
  if (!Number.isFinite(volume)) return DEFAULT_BELL_VOLUME
  return Math.min(100, Math.max(0, Math.round(volume)))
}

function stopActiveChime(): void {
  if (!activeChime) return

  for (const oscillator of activeChime.oscillators) {
    try {
      oscillator.stop()
    } catch {
      // Осциллятор уже остановлен.
    }
    oscillator.disconnect()
  }

  activeChime.master.disconnect()
  activeChime = null
}

function scheduleChime(ctx: AudioContext, volume: number): void {
  stopActiveChime()

  const startAt = ctx.currentTime + 0.02
  // Квадратичная кривая ближе к восприятию громкости: 50 % звучит заметно тише 100 %.
  const level = (volume / 100) ** 2 * 0.5
  const master = ctx.createGain()
  master.gain.setValueAtTime(level, startAt)
  master.connect(ctx.destination)

  const oscillators: OscillatorNode[] = []

  for (const [index, offset] of STRIKE_OFFSETS.entries()) {
    // Каждый следующий удар чуть тише — получается мягкий перезвон.
    const strikeLevel = 1 - index * 0.18

    for (const partial of PARTIALS) {
      const strikeAt = startAt + offset
      const endAt = Math.min(
        strikeAt + partial.decay,
        startAt + CHIME_DURATION_SECONDS,
      )
      if (endAt <= strikeAt) continue

      const oscillator = ctx.createOscillator()
      const envelope = ctx.createGain()

      oscillator.type = 'sine'
      oscillator.frequency.setValueAtTime(
        BASE_FREQUENCY * partial.ratio,
        strikeAt,
      )

      envelope.gain.setValueAtTime(0, strikeAt)
      envelope.gain.linearRampToValueAtTime(
        partial.gain * strikeLevel,
        strikeAt + 0.005,
      )
      envelope.gain.exponentialRampToValueAtTime(0.0001, endAt)

      oscillator.connect(envelope)
      envelope.connect(master)
      oscillator.start(strikeAt)
      oscillator.stop(endAt + 0.02)
      oscillators.push(oscillator)
    }
  }

  // Гарантированно уводим хвост в тишину к трём секундам.
  const tailAt = startAt + CHIME_DURATION_SECONDS - 0.15
  master.gain.setValueAtTime(level, tailAt)
  master.gain.exponentialRampToValueAtTime(
    0.0001,
    startAt + CHIME_DURATION_SECONDS,
  )

  activeChime = { master, oscillators }

  window.setTimeout(
    () => {
      if (activeChime?.master === master) stopActiveChime()
    },
    (startAt - ctx.currentTime + CHIME_DURATION_SECONDS) * 1000 + 100,
  )
}

/** Проигрывает колокольчик завершения (3 секунды). 0 — без звука. */
export function playCompletionChime(volume: number = DEFAULT_BELL_VOLUME): void {
  const safeVolume = clampVolume(volume)
  if (safeVolume <= 0) return

  const ctx = getAudioContext()
  if (!ctx) return

  if (ctx.state === 'suspended') {
    void ctx.resume().then(
      () => scheduleChime(ctx, safeVolume),
      () => {
        // Браузер всё ещё не разрешает звук — молча пропускаем.
      },
    )
  } else {
    scheduleChime(ctx, safeVolume)
  }
}
