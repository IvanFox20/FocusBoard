// ============================================================
// Enums (совпадают с FocusBoard.Server.Domain)
// ============================================================

export type TaskItemPriority = 'Low' | 'Medium' | 'High'
export type TaskItemStatus = 'Todo' | 'InProgress' | 'Done'

export const TASK_ITEM_PRIORITIES: TaskItemPriority[] = ['Low', 'Medium', 'High']

// Статусы, которые видит пользователь. InProgress остаётся в модели и API
// (TaskItemStatus), но интерфейс его не выставляет и не предлагает в фильтре.
export const TASK_STATUSES: TaskItemStatus[] = ['Todo', 'Done']

export const PRIORITY_LABELS: Record<TaskItemPriority, string> = {
  Low: 'Низкий',
  Medium: 'Средний',
  High: 'Высокий',
}

export const STATUS_LABELS: Record<TaskItemStatus, string> = {
  Todo: 'К выполнению',
  InProgress: 'В работе',
  Done: 'Выполнено',
}

/**
 * Подпись статуса для UI. «В работе» из интерфейса убран, поэтому
 * легаси-задачи со статусом InProgress показываем как «К выполнению».
 */
export function statusLabel(status: TaskItemStatus): string {
  return status === 'InProgress' ? STATUS_LABELS.Todo : STATUS_LABELS[status]
}

// ============================================================
// Projects
// ============================================================

export interface CreateProjectRequest {
  name: string
  color: string
}

export interface UpdateProjectRequest {
  name: string
  color: string
}

export interface CreateProjectProjectDto {
  id: number
  name: string
  color: string
}

export interface GetProjectsProjectDto {
  id: number
  name: string
  color: string
  taskCount: number
}

export interface UpdateProjectProjectDto {
  id: number
  name: string
  color: string
}

// ============================================================
// Tasks
// ============================================================

export interface CreateTaskRequest {
  title: string
  description?: string | null
  priority: TaskItemPriority
  estimateMinutes?: number | null
  projectId: number
  tagIds: number[]
}

export interface UpdateTaskRequest {
  title: string
  description?: string | null
  priority: TaskItemPriority
  status: TaskItemStatus
  estimateMinutes?: number | null
  sortOrder: number
  tagIds: number[]
}

export interface GetTasksRequest {
  projectId?: number | null
  status?: TaskItemStatus | null
}

export interface TaskItemDto {
  id: number
  title: string
  description: string | null
  priority: TaskItemPriority
  status: TaskItemStatus
  estimateMinutes: number | null
  trackedSeconds: number
  completedSessionsCount: number
  sortOrder: number
  projectId: number
  tags: TagDto[]
}

export interface TaskFormPayload {
  title: string
  description: string | null
  priority: TaskItemPriority
  estimateMinutes: number | null
  tagIds: number[]
}

// ============================================================
// Sessions & Settings
// ============================================================

export type SessionMode = 'Focus' | 'ShortBreak' | 'LongBreak'
export type SessionStatus = 'Running' | 'Completed' | 'Interrupted' | 'Skipped'

export const SESSION_MODE_LABELS: Record<SessionMode, string> = {
  Focus: 'Фокус',
  ShortBreak: 'Короткий перерыв',
  LongBreak: 'Длинный перерыв',
}

export const SESSION_MODE_ICONS: Record<SessionMode, string> = {
  Focus: '🍅',
  ShortBreak: '☕',
  LongBreak: '🌴',
}

export type WeekStartDay = 'Monday' | 'Saturday' | 'Sunday'

export const WEEK_START_LABELS: Record<WeekStartDay, string> = {
  Monday: 'Понедельник',
  Saturday: 'Суббота',
  Sunday: 'Воскресенье',
}

export interface SettingsDto {
  focusDurationMinutes: number
  shortBreakMinutes: number
  longBreakMinutes: number
  sessionsBeforeLongBreak: number
  autoStartBreak: boolean
  autoStartNextFocus: boolean
  weekStartDay: WeekStartDay
  showCat: boolean    
}

export interface UpdateSettingsRequest {
  focusDurationMinutes: number
  shortBreakMinutes: number
  longBreakMinutes: number
  sessionsBeforeLongBreak: number
  autoStartBreak: boolean
  autoStartNextFocus: boolean
  weekStartDay: WeekStartDay
  showCat: boolean    
}

export interface SessionDto {
  id: number
  taskItemId: number | null
  mode: SessionMode
  status: SessionStatus
  startedAt: string
  endedAt: string | null
  pausedAt: string | null
  totalPausedSeconds: number
  plannedDurationSeconds: number
  actualDurationSeconds: number | null
}

export interface ActiveSessionDto {
  id: number
  taskItemId: number | null
  mode: SessionMode
  startedAt: string
  pausedAt: string | null
  totalPausedSeconds: number
  plannedDurationSeconds: number
  remainingSeconds: number
  elapsedSeconds: number
}

export interface StartSessionRequest {
  taskItemId: number | null
  mode: SessionMode
}

// ============================================================
// Stats
// ============================================================

export type StatsPeriod = 'week' | 'month' | 'year'

export const STATS_PERIOD_LABELS: Record<StatsPeriod, string> = {
  week: 'Неделя',
  month: 'Месяц',
  year: 'Год',
}

export interface StatsSegmentDto {
  projectId: number | null
  projectName: string
  projectColor: string
  seconds: number
}

export interface StatsBucketDto {
  label: string
  from: string
  to: string
  totalSeconds: number
  segments: StatsSegmentDto[]
}

export interface GetStatsResponse {
  period: StatsPeriod
  from: string
  to: string
  totalFocusSeconds: number
  dayStreak: number
  daysAccessed: number
  buckets: StatsBucketDto[]
}

// ============================================================
// Tags
// ============================================================

export interface TagDto {
  id: number
  name: string
  color: string
  isGlobal: boolean
  projectIds: number[]
}

export interface CreateTagRequest {
  name: string
  color: string
  isGlobal: boolean
  projectIds: number[]
}

export interface UpdateTagRequest {
  name: string
  color: string
  isGlobal: boolean
  projectIds: number[]
}


// ============================================================
// Auth
// ============================================================
export interface AuthUser {
  id: number
  email: string
}

export interface AuthResponse {
  token: string
  expiresAt: string
  userId: number
  email: string
}

export interface LoginRequest {
  email: string
  password: string
}

export interface RegisterRequest {
  email: string
  password: string
}
