import { useCallback, useEffect, useMemo, useRef, useState } from 'react'
import {
  cancelOwnBooking,
  getOwnBookings,
  isUnpaidCompleted,
  rateOwnBooking,
  regenerateStartCode,
  type Booking,
} from '../api/bookingApi'
import { ConfirmDialog } from '../components/ConfirmDialog'
import { RateJobDialog } from '../components/RateJobDialog'
import type { RowAction } from '../components/RowActionsMenu'
import { toErrorMessage } from '../providers/useActionRunner'
import { useAsyncData } from '../shared/useAsyncData'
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
  const [error, setError] = useState('')
  const [ratingError, setRatingError] = useState('')
  const [statusMessage, setStatusMessage] = useState('')
  const statusMessageRef = useRef<HTMLParagraphElement>(null)
  const getStatusMessage = useCallback(() => statusMessageRef.current, [])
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

    setError('')
    setStatusMessage('')
    setIsSaving(true)

    try {
      replaceBooking(await cancelOwnBooking(token, bookingPendingCancel.id))
      setStatusMessage('Booking cancelled.')
    } catch (cancelError) {
      setError(toErrorMessage(cancelError, 'The booking could not be cancelled.'))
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
    setError('')
    setStatusMessage('')
    setIsSaving(true)

    try {
      replaceBooking(await rateOwnBooking(token, bookingPendingRate.id, stars, comment))
      setStatusMessage('Thanks for rating this job.')
      setBookingPendingRate(null)
    } catch (rateError) {
      setRatingError(toErrorMessage(rateError, 'The rating could not be saved.'))
    } finally {
      setIsSaving(false)
    }
  }

  async function regenerateCode(booking: Booking) {
    if (!token) {
      return
    }

    setError('')
    setStatusMessage('')
    setIsSaving(true)

    try {
      replaceBooking(await regenerateStartCode(token, booking.id))
      setStatusMessage('A new start code is ready. Share it only when the provider is at your door.')
    } catch (regenerateError) {
      setError(toErrorMessage(regenerateError, 'A new start code could not be generated.'))
    }

    await reload()
    setIsSaving(false)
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

  const dialogs = (
    <>
      {bookingPendingCancel ? (
        <ConfirmDialog
          title="Cancel this booking?"
          message={`${bookingPendingCancel.providerBusinessName} will be told the job is off, and the request will be closed.`}
          confirmLabel="Cancel booking"
          cancelLabel="Keep booking"
          isBusy={isSaving}
          onConfirm={() => void handleCancelBooking()}
          onCancel={() => setBookingPendingCancel(null)}
        />
      ) : null}

      {bookingPendingRate ? (
        <RateJobDialog
          providerBusinessName={bookingPendingRate.providerBusinessName}
          serviceName={bookingPendingRate.serviceName}
          isBusy={isSaving}
          error={ratingError}
          getFallbackFocus={getStatusMessage}
          onConfirm={(stars, comment) => void handleRateBooking(stars, comment)}
          onCancel={() => {
            if (!isSaving) {
              setBookingPendingRate(null)
              setRatingError('')
            }
          }}
        />
      ) : null}
    </>
  )

  return {
    bookings,
    loadError,
    isLoading,
    error,
    statusMessage,
    statusMessageRef,
    isSaving,
    getActions,
    regenerateCode,
    dialogs,
  }
}
