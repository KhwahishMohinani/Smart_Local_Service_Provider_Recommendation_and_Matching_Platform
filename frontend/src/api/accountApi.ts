import { sendJson } from './http'

export interface AccountProfile {
  fullName: string
  email: string
  mobileNumber: string | null
  pendingNameReview?: boolean
}

export function getAccountProfile(token: string): Promise<AccountProfile> {
  return sendJson('/api/account/profile', { token })
}

export function updateAccountProfile(token: string, fullName: string): Promise<AccountProfile> {
  return sendJson('/api/account/profile', { method: 'PUT', token, body: { fullName } })
}
