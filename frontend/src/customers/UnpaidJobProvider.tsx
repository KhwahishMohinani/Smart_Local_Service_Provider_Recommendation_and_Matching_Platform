import { useCallback, useEffect, useMemo, useRef, useState, type ReactNode } from 'react'
import { useLocation } from 'react-router-dom'
import { getOwnBookings, hasUnpaidCompletedBooking, type Booking } from '../api/bookingApi'
import { useAuth } from '../auth/useAuth'
import { UnpaidJobContext } from './useHasUnpaidCompletedBooking'

export function UnpaidJobProvider({ children }: { children: ReactNode }) {
  const { user, token } = useAuth()
  const { pathname } = useLocation()
  const customerToken = user?.role === 'Customer' ? token : null
  const [state, setState] = useState<{ token: string; hasUnpaidJob: boolean } | null>(null)
  const latestUpdate = useRef(0)

  const syncFromBookings = useCallback(
    (bookings: Booking[]) => {
      if (!customerToken) {
        return
      }

      latestUpdate.current += 1
      setState({ token: customerToken, hasUnpaidJob: hasUnpaidCompletedBooking(bookings) })
    },
    [customerToken],
  )

  const refresh = useCallback(() => {
    if (!customerToken) {
      return
    }

    const updateId = ++latestUpdate.current
    void getOwnBookings(customerToken)
      .then((bookings) => {
        if (updateId === latestUpdate.current) {
          setState({ token: customerToken, hasUnpaidJob: hasUnpaidCompletedBooking(bookings) })
        }
      })
      // Keep the last known state; the API still blocks new requests while a job is unpaid.
      .catch(() => undefined)
  }, [customerToken])

  useEffect(() => {
    // The dashboard and the booking pages load the same list and sync it back.
    if (pathname !== '/bookings' && !pathname.startsWith('/bookings/') && pathname !== '/dashboard') {
      refresh()
    }
  }, [pathname, refresh])

  const hasUnpaidJob = customerToken !== null && state?.token === customerToken && state.hasUnpaidJob
  const value = useMemo(() => ({ hasUnpaidJob, refresh, syncFromBookings }), [hasUnpaidJob, refresh, syncFromBookings])

  return <UnpaidJobContext.Provider value={value}>{children}</UnpaidJobContext.Provider>
}
