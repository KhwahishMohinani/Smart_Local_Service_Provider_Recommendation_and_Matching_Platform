import { useEffect, useState } from 'react'
import { getOwnBookings, hasUnpaidCompletedBooking } from '../api/bookingApi'

export function useHasUnpaidCompletedBooking(token: string | null) {
  const [hasUnpaidJob, setHasUnpaidJob] = useState(false)

  useEffect(() => {
    if (!token) {
      return
    }

    let isMounted = true
    void getOwnBookings(token)
      .then((bookings) => {
        if (isMounted) {
          setHasUnpaidJob(hasUnpaidCompletedBooking(bookings))
        }
      })
      .catch(() => {
        if (isMounted) {
          setHasUnpaidJob(false)
        }
      })

    return () => {
      isMounted = false
    }
  }, [token])

  return Boolean(token) && hasUnpaidJob
}
