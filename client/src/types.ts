export type TaskItemStatus = 'Todo' | 'InProgress' | 'Done'

export interface AuthResponse {
  accessToken: string
  refreshToken: string
  accessTokenExpiresAt: string
  userId: string
  username: string
  email: string
}

export interface TaskDto {
  id: string
  userId: string
  title: string
  description: string | null
  status: TaskItemStatus
  dueDate: string | null
  createdAt: string
  updatedAt: string
}

export interface CreateTaskRequest {
  title: string
  description?: string | null
  status: TaskItemStatus
  dueDate?: string | null
}

export interface UpdateTaskRequest {
  title: string
  description?: string | null
  status: TaskItemStatus
  dueDate?: string | null
}
