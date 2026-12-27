import { useEffect, useState } from 'react'
import {
  getProviderBookings,
  markProviderBookingPaid,
  startProviderBooking,
  updateProviderBookingStatus,
  type Booking,
} from '../api/bookingApi'
import { useAuth } from '../auth/useAuth'
import { BookingRatingCell } from '../components/BookingRatingCell'
import { ConfirmDialog } from '../components/ConfirmDialog'
import { DataTable, type DataTableColumn } from '../components/DataTable'
import type { RowAction } from '../components/RowActionsMenu'
import { StartJobDialog } from '../components/StartJobDialog'
import { StatusPill } from '../components/StatusPill'
import { formatLocalDateTime } from '../customers/formatServiceRequest'
import { averageRatingOf, formatAverageRatingLabel } from '../shared/formatAverageRating'
import { formatInr } from '../shared/formatInr'

const BOOKING_REFRESH_MS = 15_000
const RATING_WATCH_MS = 15 * 60_000

export function ProviderBookingsPage() {
  const { token } = useAuth()
  const [bookings, setBookings] = useState<Booking[]>([])
  const [shouldRefresh, setShouldRefresh] = useState(false)
  const [bookingPendingCancel, setBookingPendingCancel] = useState<Booking | null>(null)
  const [bookingPendingComplete, setBookingPendingComplete] = useState<Booking | null>(null)
  const [bookingPendingPaid, setBookingPendingPaid] = useState<Booking | null>(null)
  const [bookingPendingStart, setBookingPendingStart] = useState<Booking | null>(null)
  const [startError, setStartError] = useState('')
  const [error, setError] = useState('')
  const [statusMessage, setStatusMessage] = useState('')
  const [isLoading, setIsLoading] = useState(true)
  const [isSaving, setIsSaving] = useState(false)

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
        const loadedBookings = await getProviderBookings(token)
        if (isMounted) {
          setBookings(loadedBookings)
          setShouldRefresh(needsRefresh(loadedBookings, Date.now()))
        }
      } catch (loadError) {
        if (isMounted) {
          setError(loadError instanceof Error ? loadError.message : 'Unable to load your jobs.')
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

  async function reloadBookings() {
    if (!token) {
      return
    }

    const loadedBookings = await getProviderBookings(token)
    setBookings(loadedBookings)
    setShouldRefresh(needsRefresh(loadedBookings, Date.now()))
  }

  async function changeStatus(booking: Booking, status: string, message: string) {
    if (!token) {
      return
    }

    setError('')
    setStatusMessage('')
    setIsSaving(true)

    try {
      await updateProviderBookingStatus(token, booking.id, status)
      await reloadBookings()
      setStatusMessage(message)
    } catch (updateError) {
      setError(updateError instanceof Error ? updateError.message : 'The job could not be updated.')
    } finally {
      setIsSaving(false)
      setBookingPendingCancel(null)
      setBookingPendingComplete(null)
    }
  }

  async function handleMarkPaid() {
    if (!token || !bookingPendingPaid) {
      return
    }

    setError('')
    setStatusMessage('')
    setIsSaving(true)

    try {
      await markProviderBookingPaid(token, bookingPendingPaid.id)
      await reloadBookings()
      setStatusMessage('Payment marked as received.')
      setBookingPendingPaid(null)
    } catch (paidError) {
      setError(paidError instanceof Error ? paidError.message : 'Payment could not be recorded.')
      setBookingPendingPaid(null)
    } finally {
      setIsSaving(false)
    }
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
      await startProviderBooking(token, bookingPendingStart.id, otp)
      await reloadBookings()
      setStatusMessage('Job started.')
      setBookingPendingStart(null)
    } catch (startJobError) {
      setStartError(startJobError instanceof Error ? startJobError.message : 'The job could not be started.')
    } finally {
      setIsSaving(false)
    }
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

    if (booking.status === 'Completed' && booking.paymentStatus !== 'Paid') {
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

  const columns: DataTableColumn<Booking>[] = [
    {
      key: 'service',
      header: 'Job',
      render: (booking) => (
        <div>
          <strong>
            {booking.categoryName} · {booking.serviceName}
          </strong>
          <p className="field-hint">{booking.description}</p>
        </div>
      ),
    },
    {
      key: 'customer',
      header: 'Customer',
      render: (booking) => (
        <div>
          <strong>{booking.customerName}</strong>
          <p className="field-hint">{booking.address}</p>
        </div>
      ),
    },
    { key: 'slot', header: 'Slot', render: (booking) => formatLocalDateTime(booking.slotStart) },
    { key: 'price', header: 'Price', align: 'right', render: (booking) => `₹${formatInr(booking.price)}` },
    { key: 'status', header: 'Status', render: (booking) => <StatusPill status={booking.status} /> },
    {
      key: 'payment',
      header: 'Payment',
      render: (booking) =>
        booking.status === 'Completed' && booking.paymentStatus ? (
          <StatusPill status={booking.paymentStatus} />
        ) : (
          <span className="field-hint">—</span>
        ),
    },
    {
      key: 'arrival',
      header: 'Arrival',
      render: (booking) => <ArrivalHint booking={booking} />,
    },
    {
      key: 'rating',
      header: 'Rating',
      render: (booking) => (
        <BookingRatingCell
          stars={booking.customerRatingStars}
          comment={booking.customerRatingComment}
          emptyHint={
            booking.status === 'Completed' && booking.paymentStatus === 'Paid' ? 'Not rated yet' : '—'
          }
        />
      ),
    },
  ]

  if (isLoading) {
    return (
      <section className="workspace-card">
        <p>Loading jobs...</p>
      </section>
    )
  }

  return (
    <div className="workspace-page">
      <section className="workspace-hero">
        <div>
          <p className="eyebrow">Provider</p>
          <h1>My jobs</h1>
          <p>
            Bookings you accepted. When you arrive, ask the customer for the 4-digit start code, mark the job
            completed when you finish, then mark it paid after the customer pays. After payment, the customer can
            rate the job.
          </p>
        </div>
        {bookings.length > 0 || !error ? (
          <p className="provider-average-rating">
            Average rating: <strong>{formatAverageRatingLabel(averageRatingOf(ratedStars(bookings)))}</strong>
          </p>
        ) : null}
      </section>

      <section className="workspace-card">
        <DataTable
          columns={columns}
          rows={bookings}
          getRowId={(booking) => booking.id}
          emptyMessage="You have not accepted any requests yet."
          actionsLabel={(booking) => `Actions for ${booking.serviceName}`}
          getRowActions={getActions}
        />
        {error ? <p className="form-error" role="alert">{error}</p> : null}
        {statusMessage ? <p className="status-message">{statusMessage}</p> : null}
      </section>

      {bookingPendingStart ? (
        <StartJobDialog
          customerName={bookingPendingStart.customerName}
          isBusy={isSaving}
          error={startError}
          onConfirm={(otp) => void handleStartJob(otp)}
          onCancel={() => {
            if (!isSaving) {
              setBookingPendingStart(null)
              setStartError('')
            }
          }}
        />
      ) : null}

      {bookingPendingPaid ? (
        <ConfirmDialog
          title="Mark this job paid?"
          message={`Confirm you received ₹${formatInr(bookingPendingPaid.price)} from ${bookingPendingPaid.customerName}.`}
          confirmLabel="Mark paid"
          cancelLabel="Not yet"
          isBusy={isSaving}
          onConfirm={() => void handleMarkPaid()}
          onCancel={() => setBookingPendingPaid(null)}
        />
      ) : null}

      {bookingPendingComplete ? (
        <ConfirmDialog
          title="Mark this job completed?"
          message={`This records the work as finished. Payment stays unpaid until you confirm ${bookingPendingComplete.customerName} has paid, and new requests stay blocked for that customer until then.`}
          confirmLabel="Mark completed"
          cancelLabel="Keep working"
          isBusy={isSaving}
          onConfirm={() =>
            void changeStatus(
              bookingPendingComplete,
              'Completed',
              'Job marked completed. Payment stays unpaid until you confirm it.',
            )
          }
          onCancel={() => setBookingPendingComplete(null)}
        />
      ) : null}

      {bookingPendingCancel ? (
        <ConfirmDialog
          title="Cancel this job?"
          message={`${bookingPendingCancel.customerName}'s request will be offered to the next available provider.`}
          confirmLabel="Cancel job"
          cancelLabel="Keep job"
          isBusy={isSaving}
          onConfirm={() => void changeStatus(bookingPendingCancel, 'Cancelled', 'Job cancelled.')}
          onCancel={() => setBookingPendingCancel(null)}
        />
      ) : null}
    </div>
  )
}

function ratedStars(bookings: Booking[]): number[] {
  return bookings.flatMap((booking) => (booking.customerRatingStars === null ? [] : [booking.customerRatingStars]))
}

function needsRefresh(bookings: Booking[], now: number): boolean {
  return bookings.some((booking) => booking.status === 'Accepted' || isAwaitingRecentRating(booking, now))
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

function ArrivalHint({ booking }: { booking: Booking }) {
  if (booking.status === 'InProgress' || booking.status === 'Completed') {
    return <span className="field-hint">Started</span>
  }

  if (booking.status === 'Cancelled' && booking.hasStartWindowClosed) {
    return <p className="field-hint">The start window closed before this job began.</p>
  }

  if (booking.status !== 'Accepted') {
    return <span className="field-hint">—</span>
  }

  if (booking.isStartWindowOpen) {
    return <p className="field-hint">Ask the customer for the start code.</p>
  }

  if (booking.hasStartWindowClosed) {
    return <p className="field-hint">The start window has closed. This job will be cancelled.</p>
  }

  return <p className="field-hint">Start opens 15 minutes before the slot.</p>
}
