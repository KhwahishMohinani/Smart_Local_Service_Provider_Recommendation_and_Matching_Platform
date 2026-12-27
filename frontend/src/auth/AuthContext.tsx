import { useCallback, useEffect, useMemo, useState, type ReactNode } from 'react'
import {
  getCurrentUser,
  login as loginRequest,
  register as registerRequest,
  type AuthResponse,
  type LoginRequest,
  type RegisterRequest,
} from '../api/authApi'
import { AuthContext } from './useAuth'
import {
  clearSession,
  getStoredSession,
  isSessionExpired,
  saveSession,
  toSession,
  toSessionUser,
  type Session,
} from './sessionStorage'

export function AuthProvider({ children }: { children: ReactNode }) {
  const [session, setSession] = useState<Session | null>(() => getStoredSession())

  const startSession = useCallback((auth: AuthResponse) => {
    const nextSession = toSession(auth)
    saveSession(nextSession)
    setSession(nextSession)
  }, [])

  const endSession = useCallback(() => {
    clearSession()
    setSession(null)
  }, [])

  const sessionToken = session?.token
  useEffect(() => {
    if (!sessionToken) {
      return
    }

    let isCancelled = false
    getCurrentUser(sessionToken)
      .then((currentUser) => {
        if (!isCancelled) {
          setSession((current) => (current ? { ...current, user: toSessionUser(currentUser) } : current))
        }
      })
      .catch((error: unknown) => {
        // fetch rejects with a TypeError when the API is unreachable; keep the session in that case.
        if (!isCancelled && !(error instanceof TypeError)) {
          endSession()
        }
      })

    return () => {
      isCancelled = true
    }
  }, [sessionToken, endSession])

  const sessionExpiresAtUtc = session?.expiresAtUtc
  useEffect(() => {
    if (!sessionExpiresAtUtc) {
      return
    }

    const timeoutId = window.setTimeout(endSession, Math.max(Date.parse(sessionExpiresAtUtc) - Date.now(), 0))
    return () => window.clearTimeout(timeoutId)
  }, [sessionExpiresAtUtc, endSession])

  const value = useMemo(
    () => ({
      user: session?.user ?? null,
      token: session?.token ?? null,
      isAuthenticated: Boolean(session && !isSessionExpired(session)),
      async login(request: LoginRequest) {
        startSession(await loginRequest(request))
      },
      async register(request: RegisterRequest) {
        startSession(await registerRequest(request))
      },
      logout: endSession,
      updateFullName(fullName: string) {
        // Ignore a save that finishes after the user has signed out or switched accounts.
        if (!session || getStoredSession()?.token !== session.token) {
          return
        }

        const nextSession = { ...session, user: { ...session.user, fullName } }
        saveSession(nextSession)
        setSession(nextSession)
      },
    }),
    [session, startSession, endSession],
  )

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}
