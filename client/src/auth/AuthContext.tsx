import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useMemo,
  useState,
  type ReactNode,
} from 'react'
import { api, bindTokenStore } from '../api/client'
import type { AuthResponse } from '../types'

interface AuthState {
  userId: string | null
  username: string | null
  email: string | null
  accessToken: string | null
  refreshToken: string | null
}

interface AuthContextValue extends AuthState {
  isAuthenticated: boolean
  login: (username: string, password: string) => Promise<void>
  register: (username: string, email: string, password: string) => Promise<void>
  logout: () => Promise<void>
}

const AuthContext = createContext<AuthContextValue | undefined>(undefined)

function persistUser(user: Pick<AuthResponse, 'userId' | 'username' | 'email'> | null) {
  if (!user) {
    localStorage.removeItem('userId')
    localStorage.removeItem('username')
    localStorage.removeItem('email')
    return
  }
  localStorage.setItem('userId', user.userId)
  localStorage.setItem('username', user.username)
  localStorage.setItem('email', user.email)
}

export function AuthProvider({ children }: { children: ReactNode }) {
  const [state, setState] = useState<AuthState>({
    userId: localStorage.getItem('userId'),
    username: localStorage.getItem('username'),
    email: localStorage.getItem('email'),
    accessToken: localStorage.getItem('accessToken'),
    refreshToken: localStorage.getItem('refreshToken'),
  })

  const setTokens = useCallback((access: string | null, refresh: string | null) => {
    setState((prev) => ({ ...prev, accessToken: access, refreshToken: refresh }))
    if (access) localStorage.setItem('accessToken', access)
    else localStorage.removeItem('accessToken')
    if (refresh) localStorage.setItem('refreshToken', refresh)
    else localStorage.removeItem('refreshToken')
  }, [])

  const clear = useCallback(() => {
    setTokens(null, null)
    persistUser(null)
    setState({
      userId: null,
      username: null,
      email: null,
      accessToken: null,
      refreshToken: null,
    })
  }, [setTokens])

  useEffect(() => {
    bindTokenStore({
      accessToken: state.accessToken,
      refreshToken: state.refreshToken,
      setTokens,
      clear,
    })
  }, [state.accessToken, state.refreshToken, setTokens, clear])

  const applyAuth = useCallback(
    (response: AuthResponse) => {
      persistUser(response)
      setTokens(response.accessToken, response.refreshToken)
      setState({
        userId: response.userId,
        username: response.username,
        email: response.email,
        accessToken: response.accessToken,
        refreshToken: response.refreshToken,
      })
    },
    [setTokens],
  )

  const value = useMemo<AuthContextValue>(
    () => ({
      ...state,
      isAuthenticated: Boolean(state.accessToken),
      async login(username, password) {
        const response = await api.login(username, password)
        applyAuth(response)
      },
      async register(username, email, password) {
        const response = await api.register(username, email, password)
        applyAuth(response)
      },
      async logout() {
        if (state.refreshToken) {
          try {
            await api.logout(state.refreshToken)
          } catch {
            // ignore logout failures
          }
        }
        clear()
      },
    }),
    [state, applyAuth, clear],
  )

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}

export function useAuth() {
  const ctx = useContext(AuthContext)
  if (!ctx) throw new Error('useAuth must be used within AuthProvider')
  return ctx
}
