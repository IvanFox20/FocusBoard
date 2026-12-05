// ============================================================
// Enums (совпадают с FocusBoard.Server.Domain)
// ============================================================

export type TaskItemPriority = 'Low' | 'Medium' | 'High'
export type TaskItemStatus = 'Todo' | 'InProgress' | 'Done'

export const TASK_ITEM_PRIORITIES: TaskItemPriority[] = ['Low', 'Medium', 'High']
export const TASK_STATUSES: TaskItemStatus[] = ['Todo', 'InProgress', 'Done']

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
}

export interface UpdateTaskRequest {
  title: string
  description?: string | null
  priority: TaskItemPriority
  status: TaskItemStatus
  estimateMinutes?: number | null
  sortOrder: number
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
}

export interface TaskFormPayload {
  title: string
  description: string | null
  priority: TaskItemPriority
  estimateMinutes: number | null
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

export interface SettingsDto {
  focusDurationMinutes: number
  shortBreakMinutes: number
  longBreakMinutes: number
  sessionsBeforeLongBreak: number
  autoStartBreak: boolean
  autoStartNextFocus: boolean
}

export interface UpdateSettingsRequest {
  focusDurationMinutes: number
  shortBreakMinutes: number
  longBreakMinutes: number
  sessionsBeforeLongBreak: number
  autoStartBreak: boolean
  autoStartNextFocus: boolean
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
