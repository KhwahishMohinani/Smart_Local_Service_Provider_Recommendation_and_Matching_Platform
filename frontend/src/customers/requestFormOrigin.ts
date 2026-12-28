export interface RequestFormOrigin {
  to: string
  label: string
}

export interface RequestFormLocationState {
  origin?: RequestFormOrigin
}

export const DASHBOARD_ORIGIN: RequestFormOrigin = { to: '/dashboard', label: 'Back to dashboard' }
export const REQUESTS_ORIGIN: RequestFormOrigin = { to: '/requests', label: 'Back to my requests' }
export const BOOKINGS_ORIGIN: RequestFormOrigin = { to: '/bookings', label: 'Back to my bookings' }

export function requestStatusOrigin(requestId: number): RequestFormOrigin {
  return { to: `/requests/${requestId}`, label: 'Back to request status' }
}

export function requestFormState(origin: RequestFormOrigin): RequestFormLocationState {
  return { origin }
}

export function getRequestFormOrigin(state: unknown, isEdit: boolean): RequestFormOrigin {
  if (isEdit) {
    return REQUESTS_ORIGIN
  }

  const origin = (state as RequestFormLocationState | null)?.origin
  return origin?.to?.startsWith('/') ? origin : DASHBOARD_ORIGIN
}
