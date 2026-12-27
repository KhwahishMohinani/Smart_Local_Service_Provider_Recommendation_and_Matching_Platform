import { useEffect, useState } from 'react'
import { cancelOwnBooking, getOwnBookings, rateOwnBooking, regenerateStartCode, type Booking } from '../api/bookingApi'
import { useAuth } from '../auth/useAuth'
import { BookingRatingCell } from '../components/BookingRatingCell'
import { ConfirmDialog } from '../components/ConfirmDialog'
import { DataTable, type DataTableColumn } from '../components/DataTable'
import { RateJobDialog } from '../components/RateJobDialog'
import type { RowAction } from '../components/RowActionsMenu'
import { StatusPill } from '../components/StatusPill'
import { formatLocalDateTime } from '../customers/formatServiceRequest'
import { formatInr } from '../shared/formatInr'

const BOOKING_REFRESH_MS = 15_000

export function CustomerBookingsPage() {
  const { token } = useAuth()
  const [bookings, setBookings] = useState<Booking[]>([])
  const [bookingPendingCancel, setBookingPendingCancel] = useState<Booking | null>(null)
  const [bookingPendingRate, setBookingPendingRate] = useState<Booking | null>(null)
  const [error, setError] = useState('')
  const [ratingError, setRatingError] = useState('')
  const [statusMessage, setStatusMessage] = useState('')
  const [isLoading, setIsLoading] = useState(true)
  const [isSaving, setIsSaving] = useState(false)

  const shouldRefresh = bookings.some(
    (booking) =>
      booking.status === 'Accepted' ||
      booking.status === 'InProgress' ||
      (booking.status === 'Completed' && booking.paymentStatus !== 'Paid'),
  )

  useEffect(() => {
    if (!token) {
      return
    }

    let isMounted = true

    async function loadBookings() {
      if (!token) {
        return
      }

      try {
        const loadedBookings = await getOwnBookings(token)
        if (isMounted) {
          setBookings(loadedBookings)
          setError('')
        }
      } catch (loadError) {
        if (isMounted) {
          setError(loadError instanceof Error ? loadError.message : 'Unable to load your bookings.')
        }
      } finally {
        if (isMounted) {
          setIsLoading(false)
        }
      }
    }

    void loadBookings()
    const timer = shouldRefresh ? window.setInterval(() => void loadBookings(), BOOKING_REFRESH_MS) : undefined
    return () => {
      isMounted = false
      window.clearInterval(timer)
    }
  }, [shouldRefresh, token])

  if (!token) {
    return null
  }

  async function handleCancelBooking() {
    if (!token || !bookingPendingCancel) {
      return
    }

    setError('')
    setStatusMessage('')
    setIsSaving(true)

    try {
      await cancelOwnBooking(token, bookingPendingCancel.id)
      setBookings(await getOwnBookings(token))
      setStatusMessage('Booking cancelled.')
      setBookingPendingCancel(null)
    } catch (cancelError) {
      setError(cancelError instanceof Error ? cancelError.message : 'The booking could not be cancelled.')
      setBookingPendingCancel(null)
    } finally {
      setIsSaving(false)
    }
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
      await rateOwnBooking(token, bookingPendingRate.id, stars, comment)
      setBookings(await getOwnBookings(token))
      setStatusMessage('Thanks for rating this job.')
      setBookingPendingRate(null)
    } catch (rateError) {
      setRatingError(rateError instanceof Error ? rateError.message : 'The rating could not be saved.')
    } finally {
      setIsSaving(false)
    }
  }

  async function handleRegenerateStartCode(booking: Booking) {
    if (!token) {
      return
    }

    setError('')
    setStatusMessage('')
    setIsSaving(true)

    try {
      await regenerateStartCode(token, booking.id)
      setBookings(await getOwnBookings(token))
      setStatusMessage('A new start code is ready. Share it only when the provider is at your door.')
    } catch (regenerateError) {
      setError(regenerateError instanceof Error ? regenerateError.message : 'A new start code could not be generated.')
    } finally {
      setIsSaving(false)
    }
  }

  const columns: DataTableColumn<Booking>[] = [
    {
      key: 'service',
      header: 'Service',
      render: (booking) => (
        <div>
          <strong>
            {booking.categoryName} · {booking.serviceName}
          </strong>
          <p className="field-hint">{booking.address}</p>
        </div>
      ),
    },
    {
      key: 'provider',
      header: 'Provider',
      render: (booking) => (
        <div>
          <strong>{booking.providerBusinessName}</strong>
          <p className="field-hint">{booking.matchReasons.join(' · ')}</p>
        </div>
      ),
    },
    { key: 'slot', header: 'Slot', render: (booking) => formatLocalDateTime(booking.slotStart) },
    { key: 'price', header: 'Price', align: 'right', render: (booking) => `₹${formatInr(booking.price)}` },
    { key: 'status', header: 'Status', render: (booking) => <StatusPill status={booking.status} /> },
    {
      key: 'payment',
      header: 'Payment',
      render: (booking) => <PaymentCell booking={booking} />,
    },
    {
      key: 'startCode',
      header: 'Start code',
      render: (booking) => <StartCodeCell booking={booking} />,
    },
    {
      key: 'rating',
      header: 'Rating',
      render: (booking) => (
        <BookingRatingCell
          stars={booking.customerRatingStars}
          comment={booking.customerRatingComment}
          emptyHint={booking.canRate ? 'Ready to rate' : '—'}
        />
      ),
    },
  ]

  if (isLoading) {
    return (
      <section className="workspace-card">
        <p>Loading bookings...</p>
      </section>
    )
  }

  return (
    <div className="workspace-page">
      <section className="workspace-hero">
        <div>
          <p className="eyebrow">Customer</p>
          <h1>My bookings</h1>
          <p>
            Providers who accepted your requests. Share the start code only when the provider is at your door.
            You can cancel a booking until the job starts. After a job is completed, pay the published price
            to the provider offline. New requests stay blocked until the provider marks that payment received.
            Once payment is recorded, you can rate the job with 1 to 5 stars and an optional comment.
            If nobody starts the job before the arrival window closes, the booking is cancelled.
          </p>
        </div>
      </section>

      <section className="workspace-card">
        <DataTable
          columns={columns}
          rows={bookings}
          getRowId={(booking) => booking.id}
          emptyMessage="No provider has accepted one of your requests yet."
          actionsLabel={(booking) => `Actions for ${booking.serviceName}`}
          getRowActions={(booking) => {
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

            const actions: RowAction[] = [
              {
                id: 'cancel',
                label: 'Cancel booking',
                tone: 'danger',
                onSelect: () => setBookingPendingCancel(booking),
              },
            ]

            if (booking.isStartWindowOpen) {
              actions.unshift({
                id: 'new-code',
                label: 'Generate new code',
                onSelect: () => void handleRegenerateStartCode(booking),
              })
            }

            return actions
          }}
        />
        {error ? <p className="form-error" role="alert">{error}</p> : null}
        {statusMessage ? <p className="status-message">{statusMessage}</p> : null}
      </section>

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
          onConfirm={(stars, comment) => void handleRateBooking(stars, comment)}
          onCancel={() => {
            if (!isSaving) {
              setBookingPendingRate(null)
              setRatingError('')
            }
          }}
        />
      ) : null}
    </div>
  )
}

function PaymentCell({ booking }: { booking: Booking }) {
  if (booking.status !== 'Completed' || !booking.paymentStatus) {
    return <span className="field-hint">—</span>
  }

  return (
    <div>
      <StatusPill status={booking.paymentStatus} />
      <p className="field-hint">
        {booking.paymentStatus === 'Paid'
          ? 'The provider confirmed payment.'
          : `Pay ₹${formatInr(booking.price)} to the provider offline.`}
      </p>
    </div>
  )
}

function StartCodeCell({ booking }: { booking: Booking }) {
  if (booking.status === 'Cancelled' && booking.hasStartWindowClosed) {
    return <p className="field-hint">The start window closed before this job began.</p>
  }

  if (booking.status !== 'Accepted') {
    return <span className="field-hint">—</span>
  }

  if (booking.startOtp) {
    return (
      <div>
        <p className="start-code">{booking.startOtp}</p>
        <p className="field-hint">
          {booking.isStartOtpLocked
            ? 'Too many incorrect attempts. Generate a new code.'
            : 'Share only when the provider arrives.'}
        </p>
      </div>
    )
  }

  if (booking.isStartWindowOpen) {
    return <p className="field-hint">Preparing your start code...</p>
  }

  if (booking.hasStartWindowClosed) {
    return <p className="field-hint">The start window has closed. This booking will be cancelled.</p>
  }

  return (
    <p className="field-hint">Appears 15 minutes before {formatLocalDateTime(booking.slotStart)}.</p>
  )
}
