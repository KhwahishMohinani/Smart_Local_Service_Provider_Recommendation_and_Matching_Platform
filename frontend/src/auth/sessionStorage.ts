import type { AuthResponse, UserRole } from '../api/authApi'

const TOKEN_KEY = 'smartservice.token'
const USER_KEY = 'smartservice.user'

export interface SessionUser {
  userId: string
  fullName: string
  email: string
  role: UserRole
}

export function saveSession(auth: AuthResponse): void {
  localStorage.setItem(TOKEN_KEY, auth.token)
  localStorage.setItem(
    USER_KEY,
    JSON.stringify({
      userId: auth.userId,
      fullName: auth.fullName,
      email: auth.email,
      role: auth.role,
    } satisfies SessionUser),
  )
}

export function clearSession(): void {
  localStorage.removeItem(TOKEN_KEY)
  localStorage.removeItem(USER_KEY)
}

export function getStoredToken(): string | null {
  return localStorage.getItem(TOKEN_KEY)
}

export function getStoredUser(): SessionUser | null {
  const rawUser = localStorage.getItem(USER_KEY)
  if (!rawUser) {
    return null
  }

  try {
    return JSON.parse(rawUser) as SessionUser
  } catch {
    clearSession()
    return null
  }
}
