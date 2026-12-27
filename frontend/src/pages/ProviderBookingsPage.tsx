import { useMemo, useState } from 'react'
import {
  getProviderBookings,
  isUnpaidCompleted,
  markProviderBookingPaid,
  startProviderBooking,
  updateProviderBookingStatus,
  type Booking,
} from '../api/bookingApi'
import { getOwnProviderProfile } from '../api/providerApi'
import { useAuth } from '../auth/useAuth'
import { BookingRatingCell } from '../components/BookingRatingCell'
import { ConfirmDialog } from '../components/ConfirmDialog'
import type { DataTableColumn } from '../components/DataTable'
import { bookingFilters } from '../components/filters/bookingFilters'
import { FilteredDataTable } from '../components/filters/FilteredDataTable'
import type { RowFilter } from '../components/filters/tableFilters'
import type { RowAction } from '../components/RowActionsMenu'
import { StartJobDialog } from '../components/StartJobDialog'
import { StatusPill } from '../components/StatusPill'
import { formatLocalDateTime } from '../customers/formatServiceRequest'
import { formatAverageRatingLabel } from '../shared/formatAverageRating'
import { formatInr } from '../shared/formatInr'
import { useAsyncData } from '../shared/useAsyncData'

const BOOKING_REFRESH_MS = 15_000
const RATING_WATCH_MS = 15 * 60_000

const JOB_FILTERS: RowFilter<Booking>[] = [
  bookingFilters.service,
  bookingFilters.customer,
  bookingFilters.address,
  bookingFilters.slot,
  bookingFilters.status,
  bookingFilters.payment,
]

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

export function ProviderBookingsPage() {
  const { token } = useAuth()
  const loadBookings = useMemo(() => (token ? () => getProviderBookings(token) : null), [token])
  const {
    data: bookings,
    setData: setBookings,
    error: loadError,
    isLoading,
    reload,
  } = useAsyncData(loadBookings, 'Unable to load your jobs.', (current) => {
    const now = Date.now()
    return current?.some((booking) => needsRefresh(booking, now)) ? BOOKING_REFRESH_MS : undefined
  })
  // Reloading the profile when a new rating arrives keeps the stored average in step with the jobs.
  const ratedCount = bookings?.filter((booking) => booking.customerRatingStars !== null).length ?? null
  const loadProfile = useMemo(
    () => (token && ratedCount !== null ? () => getOwnProviderProfile(token) : null),
    [token, ratedCount],
  )
  const { data: profile, error: profileError } = useAsyncData(loadProfile, 'Unable to load your rating.')
  const [bookingPendingCancel, setBookingPendingCancel] = useState<Booking | null>(null)
  const [bookingPendingComplete, setBookingPendingComplete] = useState<Booking | null>(null)
  const [bookingPendingPaid, setBookingPendingPaid] = useState<Booking | null>(null)
  const [bookingPendingStart, setBookingPendingStart] = useState<Booking | null>(null)
  const [startError, setStartError] = useState('')
  const [error, setError] = useState('')
  const [statusMessage, setStatusMessage] = useState('')
  const [isSaving, setIsSaving] = useState(false)

  if (!token) {
    return null
  }

  async function changeStatus(booking: Booking, status: string, message: string) {
    if (!token) {
      return
    }

    setError('')
    setStatusMessage('')
    setIsSaving(true)

    try {
      const updated = await updateProviderBookingStatus(token, booking.id, status)
      setBookings((current) => current?.map((item) => (item.id === updated.id ? updated : item)) ?? null)
      setStatusMessage(message)
    } catch (updateError) {
      setError(updateError instanceof Error ? updateError.message : 'The job could not be updated.')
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
      const updated = await markProviderBookingPaid(token, bookingPendingPaid.id)
      setBookings((current) => current?.map((item) => (item.id === updated.id ? updated : item)) ?? null)
      setStatusMessage('Payment marked as received.')
    } catch (paidError) {
      setError(paidError instanceof Error ? paidError.message : 'Payment could not be recorded.')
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
      const updated = await startProviderBooking(token, bookingPendingStart.id, otp)
      setBookings((current) => current?.map((item) => (item.id === updated.id ? updated : item)) ?? null)
      setStatusMessage('Job started.')
      setBookingPendingStart(null)
    } catch (startJobError) {
      setStartError(startJobError instanceof Error ? startJobError.message : 'The job could not be started.')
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
        {profile && !profileError ? (
          <p className="provider-average-rating">
            Average rating: <strong>{formatAverageRatingLabel(profile.averageRating)}</strong>
          </p>
        ) : null}
      </section>

      <section className="workspace-card">
        {bookings ? (
          <FilteredDataTable
            filters={JOB_FILTERS}
            columns={columns}
            rows={bookings}
            getRowId={(booking) => booking.id}
            emptyMessage="You have not accepted any requests yet."
            actionsLabel={(booking) => `Actions for ${booking.serviceName}`}
            getRowActions={getActions}
          />
        ) : null}
        {loadError ? <p className="form-error" role="alert">{loadError}</p> : null}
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
