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
  estimatePomodoros?: number | null
  projectId: number
}

export interface UpdateTaskRequest {
  title: string
  description?: string | null
  priority: TaskItemPriority
  status: TaskItemStatus
  estimatePomodoros?: number | null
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
  estimatePomodoros: number | null
  sortOrder: number
  projectId: number
}
