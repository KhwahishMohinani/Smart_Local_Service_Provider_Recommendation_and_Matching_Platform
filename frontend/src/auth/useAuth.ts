import { createContext, useContext } from 'react'
import type { LoginRequest, RegisterRequest } from '../api/authApi'
import type { SessionUser } from './sessionStorage'

export interface AuthContextValue {
  user: SessionUser | null
  token: string | null
  isAuthenticated: boolean
  login: (request: LoginRequest) => Promise<void>
  register: (request: RegisterRequest) => Promise<void>
  logout: () => void
  updateFullName: (fullName: string) => void
}

export const AuthContext = createContext<AuthContextValue | undefined>(undefined)

export function useAuth(): AuthContextValue {
  const context = useContext(AuthContext)
  if (!context) {
    throw new Error('useAuth must be used within AuthProvider.')
  }

  return context
}
