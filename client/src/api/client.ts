import type { AuthResponse, CreateTaskRequest, TaskDto, UpdateTaskRequest } from '../types'

const API_BASE = import.meta.env.VITE_API_BASE_URL ?? 'http://localhost:5080'

type TokenStore = {
  accessToken: string | null
  refreshToken: string | null
  setTokens: (access: string | null, refresh: string | null) => void
  clear: () => void
}

let tokenStore: TokenStore = {
  accessToken: localStorage.getItem('accessToken'),
  refreshToken: localStorage.getItem('refreshToken'),
  setTokens(access, refresh) {
    this.accessToken = access
    this.refreshToken = refresh
    if (access) localStorage.setItem('accessToken', access)
    else localStorage.removeItem('accessToken')
    if (refresh) localStorage.setItem('refreshToken', refresh)
    else localStorage.removeItem('refreshToken')
  },
  clear() {
    this.setTokens(null, null)
  },
}

export function bindTokenStore(store: TokenStore) {
  tokenStore = store
}

async function parseError(response: Response): Promise<never> {
  let message = `Request failed (${response.status})`
  try {
    const body = await response.json()
    if (body?.error) message = body.error
  } catch {
    // ignore
  }
  throw new Error(message)
}

let refreshPromise: Promise<boolean> | null = null

async function doRefresh(): Promise<boolean> {
  if (!tokenStore.refreshToken) return false
  const response = await fetch(`${API_BASE}/api/auth/refresh`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ refreshToken: tokenStore.refreshToken }),
  })
  if (!response.ok) {
    tokenStore.clear()
    return false
  }
  const data = (await response.json()) as AuthResponse
  tokenStore.setTokens(data.accessToken, data.refreshToken)
  return true
}

/** Single-flight refresh so parallel 401s share one rotation. */
async function refreshAccessToken(): Promise<boolean> {
  if (!refreshPromise) {
    refreshPromise = doRefresh().finally(() => {
      refreshPromise = null
    })
  }
  return refreshPromise
}

type RequestOptions = {
  /** Retry once after a silent refresh (default true). */
  retry?: boolean
  /** Attach Bearer access token (default true). */
  auth?: boolean
}

async function request<T>(
  path: string,
  init: RequestInit = {},
  options: RequestOptions = {},
): Promise<T> {
  const { retry = true, auth = true } = options
  const headers = new Headers(init.headers)
  if (!headers.has('Content-Type') && init.body) {
    headers.set('Content-Type', 'application/json')
  }
  if (auth && tokenStore.accessToken) {
    headers.set('Authorization', `Bearer ${tokenStore.accessToken}`)
  }

  const response = await fetch(`${API_BASE}${path}`, { ...init, headers })
  if (response.status === 401 && retry) {
    const refreshed = await refreshAccessToken()
    if (refreshed) {
      return request<T>(path, init, { ...options, retry: false })
    }
  }

  if (!response.ok) {
    await parseError(response)
  }

  if (response.status === 204) {
    return undefined as T
  }

  return (await response.json()) as T
}

export const api = {
  register(username: string, email: string, password: string) {
    return request<AuthResponse>('/api/auth/register', {
      method: 'POST',
      body: JSON.stringify({ username, email, password }),
    })
  },
  login(username: string, password: string) {
    return request<AuthResponse>('/api/auth/login', {
      method: 'POST',
      body: JSON.stringify({ username, password }),
    })
  },
  /** Public endpoint: never attach/refresh access tokens (avoids rotating before revoke). */
  logout(refreshToken: string) {
    return request<void>(
      '/api/auth/logout',
      {
        method: 'POST',
        body: JSON.stringify({ refreshToken }),
      },
      { retry: false, auth: false },
    )
  },
  getTasks() {
    return request<TaskDto[]>('/api/tasks')
  },
  createTask(payload: CreateTaskRequest) {
    return request<TaskDto>('/api/tasks', {
      method: 'POST',
      body: JSON.stringify(payload),
    })
  },
  updateTask(id: string, payload: UpdateTaskRequest) {
    return request<TaskDto>(`/api/tasks/${id}`, {
      method: 'PUT',
      body: JSON.stringify(payload),
    })
  },
  deleteTask(id: string) {
    return request<void>(`/api/tasks/${id}`, { method: 'DELETE' })
  },
}
