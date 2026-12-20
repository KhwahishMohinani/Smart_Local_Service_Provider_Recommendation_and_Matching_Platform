import { useMemo, useState, type ReactNode } from 'react'
import { login as loginRequest, register as registerRequest, type LoginRequest, type RegisterRequest } from '../api/authApi'
import { AuthContext } from './useAuth'
import { clearSession, getStoredToken, getStoredUser, saveSession, type SessionUser } from './sessionStorage'

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<SessionUser | null>(() => getStoredUser())
  const [token, setToken] = useState<string | null>(() => getStoredToken())

  const value = useMemo(
    () => ({
      user,
      token,
      isAuthenticated: Boolean(user && token),
      async login(request: LoginRequest) {
        const auth = await loginRequest(request)
        saveSession(auth)
        setToken(auth.token)
        setUser({
          userId: auth.userId,
          fullName: auth.fullName,
          email: auth.email,
          role: auth.role,
        })
      },
      async register(request: RegisterRequest) {
        const auth = await registerRequest(request)
        saveSession(auth)
        setToken(auth.token)
        setUser({
          userId: auth.userId,
          fullName: auth.fullName,
          email: auth.email,
          role: auth.role,
        })
      },
      logout() {
        clearSession()
        setToken(null)
        setUser(null)
      },
    }),
    [token, user],
  )

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}
