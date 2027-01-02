import type { PostalAddress } from '../address/postalAddress'
import { sendJson } from './http'

export interface AccountProfile {
  fullName: string
  email: string
  mobileNumber: string | null
  pendingNameReview?: boolean
  postalAddress?: PostalAddress | null
  address?: string | null
}

export function getAccountProfile(token: string): Promise<AccountProfile> {
  return sendJson('/api/account/profile', { token })
}

export function updateAccountProfile(
  token: string,
  fullName: string,
  address?: PostalAddress,
): Promise<AccountProfile> {
  return sendJson('/api/account/profile', {
    method: 'PUT',
    token,
    body: address ? { fullName, address } : { fullName },
  })
}
