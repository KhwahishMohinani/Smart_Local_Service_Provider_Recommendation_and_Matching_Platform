import { createContext, useContext, useEffect, useRef } from 'react'
import type { Booking } from '../api/bookingApi'
import type { ServiceRequest } from '../api/serviceRequestApi'

export interface UnpaidJobContextValue {
  hasUnpaidJob: boolean
  refresh: () => void
  syncFromBookings: (bookings: Booking[]) => void
}

export const UnpaidJobContext = createContext<UnpaidJobContextValue | undefined>(undefined)

export function useUnpaidJob(): UnpaidJobContextValue {
  const context = useContext(UnpaidJobContext)
  if (!context) {
    throw new Error('useUnpaidJob must be used within UnpaidJobProvider.')
  }

  return context
}

export function useHasUnpaidCompletedBooking(): boolean {
  return useUnpaidJob().hasUnpaidJob
}

/**
 * Refreshes the shared unpaid-job state when a request's job or payment status changes.
 */
export function useRefreshUnpaidJobOnChange(requests: ServiceRequest[] | null) {
  const { refresh } = useUnpaidJob()
  const previous = useRef<string | null>(null)
  const signature = requests
    ? requests
        .map((request) => {
          const provider = request.matchedProvider
          return provider ? `${provider.bookingId}:${provider.bookingStatus}:${provider.paymentStatus ?? ''}` : ''
        })
        .join('|')
    : null

  useEffect(() => {
    if (signature === null) {
      return
    }

    if (previous.current !== null && previous.current !== signature) {
      refresh()
    }
    previous.current = signature
  }, [refresh, signature])
}
