import { useCallback, useEffect } from 'react'
import { getOwnBookings, isUnpaidCompleted, type Booking } from '../../api/bookingApi'
import { getOwnServiceRequests, type ServiceRequest } from '../../api/serviceRequestApi'
import { useUnpaidJob } from '../../customers/useHasUnpaidCompletedBooking'
import { useAsyncData } from '../../shared/useAsyncData'
import { isUpcoming, replaceBooking } from '../bookingSummary'

const ACTIVITY_REFRESH_MS = 15_000

interface CustomerActivity {
  requests: ServiceRequest[]
  bookings: Booking[]
}

export function useCustomerActivity(token: string) {
  const { hasUnpaidJob, syncFromBookings } = useUnpaidJob()
  const loadActivity = useCallback(() => loadCustomerActivity(token), [token])
  const { data, setData, error, isLoading } = useAsyncData(loadActivity, 'Unable to load your dashboard.', (current) =>
    current && needsRefresh(current) ? ACTIVITY_REFRESH_MS : undefined,
  )

  useEffect(() => {
    if (data) {
      syncFromBookings(data.bookings)
    }
  }, [data, syncFromBookings])

  function updateBooking(updated: Booking) {
    setData((current) => current && { ...current, bookings: replaceBooking(current.bookings, updated) })
  }

  return { activity: data, hasUnpaidJob, error, isLoading, updateBooking }
}

async function loadCustomerActivity(token: string): Promise<CustomerActivity> {
  const [requests, bookings] = await Promise.all([getOwnServiceRequests(token), getOwnBookings(token)])
  return { requests, bookings }
}

function needsRefresh({ requests, bookings }: CustomerActivity): boolean {
  return (
    requests.some((request) => request.status === 'Matching') ||
    bookings.some((booking) => isUpcoming(booking) || isUnpaidCompleted(booking.status, booking.paymentStatus))
  )
}
