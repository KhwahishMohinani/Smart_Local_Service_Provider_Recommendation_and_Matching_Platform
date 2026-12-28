import { useCallback, useEffect, useMemo, useRef, useState } from 'react'
import {
  cancelOwnBooking,
  getOwnBookings,
  isUnpaidCompleted,
  rateOwnBooking,
  regenerateStartCode,
  type Booking,
} from '../api/bookingApi'
import { useAuth } from '../auth/useAuth'
import { BookingRatingCell } from '../components/BookingRatingCell'
import { ConfirmDialog } from '../components/ConfirmDialog'
import type { DataTableColumn } from '../components/DataTable'
import { bookingFilters } from '../components/filters/bookingFilters'
import { FilteredDataTable } from '../components/filters/FilteredDataTable'
import type { RowFilter } from '../components/filters/tableFilters'
import { RateJobDialog } from '../components/RateJobDialog'
import type { RowAction } from '../components/RowActionsMenu'
import { StatusPill } from '../components/StatusPill'
import { formatLocalDateTime } from '../customers/formatServiceRequest'
import { useUnpaidJob } from '../customers/useHasUnpaidCompletedBooking'
import { formatInr } from '../shared/formatInr'
import { MAX_STARS, MIN_STARS } from '../shared/ratingRules'
import { useAsyncData } from '../shared/useAsyncData'

const BOOKING_REFRESH_MS = 15_000

const BOOKING_FILTERS: RowFilter<Booking>[] = [
  bookingFilters.service,
  bookingFilters.provider,
  bookingFilters.address,
  bookingFilters.slot,
  bookingFilters.status,
  bookingFilters.payment,
]

function needsRefresh(booking: Booking): boolean {
  return (
    booking.status === 'Accepted' ||
    booking.status === 'InProgress' ||
    isUnpaidCompleted(booking.status, booking.paymentStatus)
  )
}

export function CustomerBookingsPage() {
  const { token } = useAuth()
  const loadBookings = useMemo(() => (token ? () => getOwnBookings(token) : null), [token])
  const {
    data: bookings,
    setData: setBookings,
    error: loadError,
    isLoading,
    reload,
  } = useAsyncData(loadBookings, 'Unable to load your bookings.', (current) =>
    current?.some(needsRefresh) ? BOOKING_REFRESH_MS : undefined,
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
      const updated = await cancelOwnBooking(token, bookingPendingCancel.id)
      setBookings((current) => current?.map((item) => (item.id === updated.id ? updated : item)) ?? null)
      setStatusMessage('Booking cancelled.')
    } catch (cancelError) {
      setError(cancelError instanceof Error ? cancelError.message : 'The booking could not be cancelled.')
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
      const updated = await rateOwnBooking(token, bookingPendingRate.id, stars, comment)
      setBookings((current) => current?.map((item) => (item.id === updated.id ? updated : item)) ?? null)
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
      const updated = await regenerateStartCode(token, booking.id)
      setBookings((current) => current?.map((item) => (item.id === updated.id ? updated : item)) ?? null)
      setStatusMessage('A new start code is ready. Share it only when the provider is at your door.')
    } catch (regenerateError) {
      setError(regenerateError instanceof Error ? regenerateError.message : 'A new start code could not be generated.')
    }

    await reload()
    setIsSaving(false)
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
            Once payment is recorded, you can rate the job with {MIN_STARS} to {MAX_STARS} stars and an optional
            comment. If nobody starts the job before the arrival window closes, the booking is cancelled.
          </p>
        </div>
      </section>

      <section className="workspace-card">
        {bookings ? (
          <FilteredDataTable
            filters={BOOKING_FILTERS}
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
        ) : null}
        {loadError ? <p className="form-error" role="alert">{loadError}</p> : null}
        {error ? <p className="form-error" role="alert">{error}</p> : null}
        {statusMessage ? (
          <p ref={statusMessageRef} tabIndex={-1} className="status-message">
            {statusMessage}
          </p>
        ) : null}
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
        {isUnpaidCompleted(booking.status, booking.paymentStatus)
          ? `Pay ₹${formatInr(booking.price)} to the provider offline.`
          : 'The provider confirmed payment.'}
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
