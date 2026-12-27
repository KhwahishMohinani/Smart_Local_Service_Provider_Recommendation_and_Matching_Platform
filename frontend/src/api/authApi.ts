export type UserRole = 'Customer' | 'Provider' | 'Admin'

export interface AuthResponse {
  token: string
  expiresAtUtc: string
  userId: string
  fullName: string
  email: string
  role: UserRole
}

export interface CurrentUserResponse {
  userId: string
  fullName: string
  email: string
  role: UserRole
}

export interface LoginRequest {
  email: string
  password: string
}

export interface RegisterRequest {
  fullName: string
  email: string
  mobileNumber: string
  password: string
  role: Exclude<UserRole, 'Admin'>
}

interface ApiErrorPayload {
  message?: string
  errors?: string[]
}

async function readErrorMessage(response: Response): Promise<string> {
  try {
    const payload = (await response.json()) as ApiErrorPayload
    if (payload.errors && payload.errors.length > 0) {
      return payload.errors.join(' ')
    }

    if (payload.message) {
      return payload.message
    }
  } catch {
    // Keep a generic message when the API does not return JSON.
  }

  return 'Unable to complete the request. Please try again.'
}

async function postAuth(path: string, body: LoginRequest | RegisterRequest): Promise<AuthResponse> {
  const response = await fetch(path, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(body),
  })

  if (!response.ok) {
    throw new Error(await readErrorMessage(response))
  }

  return (await response.json()) as AuthResponse
}

export function login(request: LoginRequest): Promise<AuthResponse> {
  return postAuth('/api/auth/login', request)
}

export function register(request: RegisterRequest): Promise<AuthResponse> {
  return postAuth('/api/auth/register', request)
}

export async function getCurrentUser(token: string): Promise<CurrentUserResponse> {
  const response = await fetch('/api/auth/me', {
    headers: { Authorization: `Bearer ${token}` },
  })

  if (!response.ok) {
    throw new Error(await readErrorMessage(response))
  }

  return (await response.json()) as CurrentUserResponse
}
