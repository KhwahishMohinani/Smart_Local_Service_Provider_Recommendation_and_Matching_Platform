import { useEffect, useMemo, useState } from 'react'
import {
  cancelOwnBooking,
  getOwnBookings,
  isUnpaidCompleted,
  rateOwnBooking,
  type Booking,
} from '../api/bookingApi'
import type { RowAction } from '../components/RowActionsMenu'
import { toErrorMessage } from '../providers/useActionRunner'
import { useAsyncData } from '../shared/useAsyncData'
import { useToast } from '../toast/useToast'
import { useUnpaidJob } from './useHasUnpaidCompletedBooking'

const BOOKING_REFRESH_MS = 15_000

function needsRefresh(booking: Booking): boolean {
  return (
    booking.status === 'Accepted' ||
    booking.status === 'InProgress' ||
    isUnpaidCompleted(booking.status, booking.paymentStatus)
  )
}

/**
 * Loads the customer's bookings and provides the actions and dialogs shared by the list and details pages.
 * Pass `watchId` to refresh only while that booking is still changing.
 */
export function useCustomerBookings(token: string | null, watchId?: number) {
  const { showSuccess, showError, getLatestToast } = useToast()
  const loadBookings = useMemo(() => (token ? () => getOwnBookings(token) : null), [token])
  const {
    data: bookings,
    setData: setBookings,
    error: loadError,
    isLoading,
    reload,
  } = useAsyncData(loadBookings, 'Unable to load your bookings.', (current) =>
    current?.some((booking) => (watchId === undefined || booking.id === watchId) && needsRefresh(booking))
      ? BOOKING_REFRESH_MS
      : undefined,
  )
  const [bookingPendingCancel, setBookingPendingCancel] = useState<Booking | null>(null)
  const [bookingPendingRate, setBookingPendingRate] = useState<Booking | null>(null)
  const [ratingError, setRatingError] = useState('')
  const [isSaving, setIsSaving] = useState(false)
  const { syncFromBookings } = useUnpaidJob()

  useEffect(() => {
    if (bookings) {
      syncFromBookings(bookings)
    }
  }, [bookings, syncFromBookings])

  function replaceBooking(updated: Booking) {
    setBookings((current) => current?.map((item) => (item.id === updated.id ? updated : item)) ?? null)
  }

  async function handleCancelBooking() {
    if (!token || !bookingPendingCancel) {
      return
    }

    setIsSaving(true)

    try {
      replaceBooking(await cancelOwnBooking(token, bookingPendingCancel.id))
      showSuccess('Booking cancelled.')
    } catch (cancelError) {
      showError(toErrorMessage(cancelError, 'The booking could not be cancelled.'))
    }

    await reload()
    setIsSaving(false)
    setBookingPendingCancel(null)
  }

  async function handleRateBooking(stars: number, comment: string) {
    if (!token || !bookingPendingRate) {
      return
    }

    setRatingError('')
    setIsSaving(true)

    try {
      replaceBooking(await rateOwnBooking(token, bookingPendingRate.id, stars, comment))
      showSuccess('Thanks for rating this job.')
      setBookingPendingRate(null)
    } catch (rateError) {
      setRatingError(toErrorMessage(rateError, 'The rating could not be saved.'))
    } finally {
      setIsSaving(false)
    }
  }

  function getActions(booking: Booking): RowAction[] {
    if (booking.canRate) {
      return [
        {
          id: 'rate',
          label: 'Rate this job',
          onSelect: () => {
            setRatingError('')
            setBookingPendingRate(booking)
          },
        },
      ]
    }

    if (booking.status !== 'Accepted') {
      return []
    }

    return [
      {
        id: 'cancel',
        label: 'Cancel booking',
        tone: 'danger',
        onSelect: () => setBookingPendingCancel(booking),
      },
    ]
  }

  const dialogProps = {
    bookingPendingCancel,
    bookingPendingRate,
    isSaving,
    ratingError,
    getStatusMessage: getLatestToast,
    onConfirmCancel: () => void handleCancelBooking(),
    onCancelCancel: () => setBookingPendingCancel(null),
    onConfirmRate: (stars: number, comment: string) => void handleRateBooking(stars, comment),
    onCancelRate: () => {
      if (!isSaving) {
        setBookingPendingRate(null)
        setRatingError('')
      }
    },
  }

  return {
    bookings,
    loadError,
    isLoading,
    isSaving,
    getActions,
    dialogProps,
  }
}
