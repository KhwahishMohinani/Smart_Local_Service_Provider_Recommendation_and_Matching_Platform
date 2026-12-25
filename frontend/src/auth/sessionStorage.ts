import type { AuthResponse, UserRole } from '../api/authApi'

const TOKEN_KEY = 'smartservice.token'
const USER_KEY = 'smartservice.user'
const EXPIRES_AT_KEY = 'smartservice.expiresAtUtc'

export interface SessionUser {
  userId: string
  fullName: string
  email: string
  role: UserRole
}

export interface Session {
  token: string
  user: SessionUser
  expiresAtUtc: string
}

export function toSessionUser(user: SessionUser): SessionUser {
  return {
    userId: user.userId,
    fullName: user.fullName,
    email: user.email,
    role: user.role,
  }
}

export function toSession(auth: AuthResponse): Session {
  return { token: auth.token, user: toSessionUser(auth), expiresAtUtc: auth.expiresAtUtc }
}

export function isSessionExpired(session: Session): boolean {
  const expiresAt = Date.parse(session.expiresAtUtc)
  return Number.isNaN(expiresAt) || expiresAt <= Date.now()
}

export function saveSession(session: Session): void {
  localStorage.setItem(TOKEN_KEY, session.token)
  localStorage.setItem(USER_KEY, JSON.stringify(session.user))
  localStorage.setItem(EXPIRES_AT_KEY, session.expiresAtUtc)
}

export function clearSession(): void {
  localStorage.removeItem(TOKEN_KEY)
  localStorage.removeItem(USER_KEY)
  localStorage.removeItem(EXPIRES_AT_KEY)
}

export function getStoredSession(): Session | null {
  const token = localStorage.getItem(TOKEN_KEY)
  const rawUser = localStorage.getItem(USER_KEY)
  const expiresAtUtc = localStorage.getItem(EXPIRES_AT_KEY)
  if (!token || !rawUser || !expiresAtUtc) {
    clearSession()
    return null
  }

  try {
    const session: Session = { token, user: JSON.parse(rawUser) as SessionUser, expiresAtUtc }
    if (isSessionExpired(session)) {
      clearSession()
      return null
    }

    return session
  } catch {
    clearSession()
    return null
  }
}
