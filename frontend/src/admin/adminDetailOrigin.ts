import { useLocation } from 'react-router-dom'

export interface AdminDetailOrigin {
  to: string
  label: string
}

interface AdminDetailState {
  origin?: AdminDetailOrigin
}

export const ADMIN_REQUESTS_ORIGIN: AdminDetailOrigin = { to: '/admin/requests', label: 'Requests' }
export const ADMIN_BOOKINGS_ORIGIN: AdminDetailOrigin = { to: '/admin/bookings', label: 'Bookings' }
export const ADMIN_UNPAID_ORIGIN: AdminDetailOrigin = { to: '/unpaid-jobs', label: 'Unpaid jobs' }

export function adminDetailState(origin: AdminDetailOrigin): AdminDetailState {
  return { origin }
}

/** Returns the list the admin came from, keeping its filters and page. */
export function useAdminDetailOrigin(fallback: AdminDetailOrigin): AdminDetailOrigin {
  const origin = (useLocation().state as AdminDetailState | null)?.origin
  return origin?.to?.startsWith('/') && origin.label ? origin : fallback
}
