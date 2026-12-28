import { useMemo, useState } from 'react'
import {
  getProviderBookings,
  isUnpaidCompleted,
  markProviderBookingPaid,
  startProviderBooking,
  updateProviderBookingStatus,
  type Booking,
} from '../api/bookingApi'
import type { RowAction } from '../components/RowActionsMenu'
import { useAsyncData } from '../shared/useAsyncData'
import { toErrorMessage } from './useActionRunner'

const BOOKING_REFRESH_MS = 15_000
const RATING_WATCH_MS = 15 * 60_000

function needsRefresh(booking: Booking, now: number): boolean {
  return booking.status === 'Accepted' || isAwaitingRecentRating(booking, now)
}

function isAwaitingRecentRating(booking: Booking, now: number): boolean {
  if (
    booking.status !== 'Completed' ||
    booking.paymentStatus !== 'Paid' ||
    booking.customerRatingStars !== null ||
    booking.paidAtUtc === null
  ) {
    return false
  }

  return now - Date.parse(booking.paidAtUtc) < RATING_WATCH_MS
}

/**
 * Loads the provider's jobs and provides the actions and dialogs shared by the list and details pages.
 * Pass `watchId` to refresh only while that job is still changing.
 */
export function useProviderBookings(token: string | null, watchId?: number) {
  const loadBookings = useMemo(() => (token ? () => getProviderBookings(token) : null), [token])
  const {
    data: bookings,
    setData: setBookings,
    error: loadError,
    isLoading,
    reload,
  } = useAsyncData(loadBookings, 'Unable to load your jobs.', (current) => {
    const now = Date.now()
    return current?.some(
      (booking) => (watchId === undefined || booking.id === watchId) && needsRefresh(booking, now),
    )
      ? BOOKING_REFRESH_MS
      : undefined
  })
  const [bookingPendingCancel, setBookingPendingCancel] = useState<Booking | null>(null)
  const [bookingPendingComplete, setBookingPendingComplete] = useState<Booking | null>(null)
  const [bookingPendingPaid, setBookingPendingPaid] = useState<Booking | null>(null)
  const [bookingPendingStart, setBookingPendingStart] = useState<Booking | null>(null)
  const [startError, setStartError] = useState('')
  const [error, setError] = useState('')
  const [statusMessage, setStatusMessage] = useState('')
  const [isSaving, setIsSaving] = useState(false)

  function replaceBooking(updated: Booking) {
    setBookings((current) => current?.map((item) => (item.id === updated.id ? updated : item)) ?? null)
  }

  async function changeStatus(booking: Booking, status: string, message: string) {
    if (!token) {
      return
    }

    setError('')
    setStatusMessage('')
    setIsSaving(true)

    try {
      replaceBooking(await updateProviderBookingStatus(token, booking.id, status))
      setStatusMessage(message)
    } catch (updateError) {
      setError(toErrorMessage(updateError, 'The job could not be updated.'))
    }

    await reload()
    setIsSaving(false)
    setBookingPendingCancel(null)
    setBookingPendingComplete(null)
  }

  async function handleMarkPaid() {
    if (!token || !bookingPendingPaid) {
      return
    }

    setError('')
    setStatusMessage('')
    setIsSaving(true)

    try {
      replaceBooking(await markProviderBookingPaid(token, bookingPendingPaid.id))
      setStatusMessage('Payment marked as received.')
    } catch (paidError) {
      setError(toErrorMessage(paidError, 'Payment could not be recorded.'))
    }

    await reload()
    setIsSaving(false)
    setBookingPendingPaid(null)
  }

  async function handleStartJob(otp: string) {
    if (!token || !bookingPendingStart) {
      return
    }

    setStartError('')
    setError('')
    setStatusMessage('')
    setIsSaving(true)

    try {
      replaceBooking(await startProviderBooking(token, bookingPendingStart.id, otp))
      setStatusMessage('Job started.')
      setBookingPendingStart(null)
    } catch (startJobError) {
      setStartError(toErrorMessage(startJobError, 'The job could not be started.'))
    }

    await reload()
    setIsSaving(false)
  }

  function getActions(booking: Booking): RowAction[] {
    if (booking.status === 'Accepted') {
      const actions: RowAction[] = []
      if (booking.isStartWindowOpen) {
        actions.push({
          id: 'start',
          label: 'Start job',
          onSelect: () => {
            setStartError('')
            setBookingPendingStart(booking)
          },
        })
      }

      actions.push({
        id: 'cancel',
        label: 'Cancel job',
        tone: 'danger',
        onSelect: () => setBookingPendingCancel(booking),
      })
      return actions
    }

    if (booking.status === 'InProgress') {
      return [
        {
          id: 'complete',
          label: 'Mark completed',
          onSelect: () => setBookingPendingComplete(booking),
        },
      ]
    }

    if (isUnpaidCompleted(booking.status, booking.paymentStatus)) {
      return [
        {
          id: 'paid',
          label: 'Mark paid',
          onSelect: () => setBookingPendingPaid(booking),
        },
      ]
    }

    return []
  }

  const dialogProps = {
    bookingPendingStart,
    bookingPendingPaid,
    bookingPendingComplete,
    bookingPendingCancel,
    isSaving,
    startError,
    onConfirmStart: (otp: string) => void handleStartJob(otp),
    onCancelStart: () => {
      if (!isSaving) {
        setBookingPendingStart(null)
        setStartError('')
      }
    },
    onConfirmPaid: () => void handleMarkPaid(),
    onCancelPaid: () => setBookingPendingPaid(null),
    onConfirmComplete: () => {
      if (bookingPendingComplete) {
        void changeStatus(
          bookingPendingComplete,
          'Completed',
          'Job marked completed. Payment stays unpaid until you confirm it.',
        )
      }
    },
    onCancelComplete: () => setBookingPendingComplete(null),
    onConfirmCancel: () => {
      if (bookingPendingCancel) {
        void changeStatus(bookingPendingCancel, 'Cancelled', 'Job cancelled.')
      }
    },
    onCancelCancelJob: () => setBookingPendingCancel(null),
  }

  return {
    bookings,
    loadError,
    isLoading,
    error,
    statusMessage,
    isSaving,
    getActions,
    dialogProps,
  }
}
