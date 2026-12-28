import { useMemo } from 'react'
import type { Booking } from '../api/bookingApi'
import { getOwnProviderProfile } from '../api/providerApi'
import { useAuth } from '../auth/useAuth'
import type { DataTableColumn } from '../components/DataTable'
import { bookingFilters } from '../components/filters/bookingFilters'
import { FilteredDataTable } from '../components/filters/FilteredDataTable'
import type { RowFilter } from '../components/filters/tableFilters'
import { SlotCell } from '../components/SlotCell'
import { StatusPill } from '../components/StatusPill'
import { ProviderBookingDialogs } from '../providers/ProviderBookingDialogs'
import { useProviderBookings } from '../providers/useProviderBookings'
import { formatAverageRatingLabel } from '../shared/formatAverageRating'
import { formatInr } from '../shared/formatInr'
import { useAsyncData } from '../shared/useAsyncData'

const JOB_FILTERS: RowFilter<Booking>[] = [
  bookingFilters.service,
  bookingFilters.customer,
  bookingFilters.address,
  bookingFilters.slot,
  bookingFilters.status,
  bookingFilters.payment,
]

const COLUMNS: DataTableColumn<Booking>[] = [
  {
    key: 'service',
    header: 'Job',
    render: (booking) => `${booking.categoryName} · ${booking.serviceName}`,
  },
  { key: 'customer', header: 'Customer', render: (booking) => booking.customerName },
  {
    key: 'slot',
    header: 'Slot',
    render: (booking) => <SlotCell value={booking.slotStart} />,
  },
  { key: 'price', header: 'Price', align: 'right', render: (booking) => `₹${formatInr(booking.price)}` },
  {
    key: 'status',
    header: 'Status',
    render: (booking) => {
      const hint = statusHint(booking)
      return (
        <div>
          <StatusPill status={booking.status} />
          {hint ? <p className="field-hint data-table-nowrap">{hint}</p> : null}
        </div>
      )
    },
  },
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
]

function statusHint(booking: Booking): string | null {
  if (booking.status !== 'Accepted') {
    return null
  }

  if (booking.isStartWindowOpen) {
    return 'Ready to start'
  }

  return booking.hasStartWindowClosed ? 'Start window closed' : null
}

export function ProviderBookingsPage() {
  const { token } = useAuth()
  const { bookings, loadError, isLoading, error, statusMessage, getActions, dialogProps } = useProviderBookings(token)
  // Reloading the profile when a new rating arrives keeps the stored average in step with the jobs.
  const ratedCount = bookings?.filter((booking) => booking.customerRatingStars !== null).length ?? null
  const loadProfile = useMemo(
    () => (token && ratedCount !== null ? () => getOwnProviderProfile(token) : null),
    [token, ratedCount],
  )
  const { data: profile, error: profileError } = useAsyncData(loadProfile, 'Unable to load your rating.')

  if (!token) {
    return null
  }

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
            columns={COLUMNS}
            rows={bookings}
            getRowId={(booking) => booking.id}
            getRowHref={(booking) => `/jobs/${booking.id}`}
            emptyMessage="You have not accepted any requests yet."
            actionsLabel={(booking) => `Actions for ${booking.serviceName}`}
            getRowActions={getActions}
          />
        ) : null}
        {loadError ? <p className="form-error" role="alert">{loadError}</p> : null}
        {error ? <p className="form-error" role="alert">{error}</p> : null}
        {statusMessage ? <p className="status-message">{statusMessage}</p> : null}
      </section>

      <ProviderBookingDialogs {...dialogProps} />
    </div>
  )
}
