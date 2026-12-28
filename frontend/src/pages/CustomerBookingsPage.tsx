import { hasUnpaidCompletedBooking, type Booking } from '../api/bookingApi'
import { useAuth } from '../auth/useAuth'
import type { DataTableColumn } from '../components/DataTable'
import { bookingFilters } from '../components/filters/bookingFilters'
import { FilteredDataTable } from '../components/filters/FilteredDataTable'
import type { RowFilter } from '../components/filters/tableFilters'
import { RequestServiceLink } from '../components/RequestServiceLink'
import { SlotCell } from '../components/SlotCell'
import { StatusPill } from '../components/StatusPill'
import { BOOKINGS_ORIGIN } from '../customers/requestFormOrigin'
import { UNPAID_JOB_MESSAGE } from '../customers/unpaidJob'
import { CustomerBookingDialogs } from '../customers/CustomerBookingDialogs'
import { useCustomerBookings } from '../customers/useCustomerBookings'
import { useUnpaidJob } from '../customers/useHasUnpaidCompletedBooking'
import { formatInr } from '../shared/formatInr'

const BOOKING_FILTERS: RowFilter<Booking>[] = [
  bookingFilters.service,
  bookingFilters.provider,
  bookingFilters.address,
  bookingFilters.slot,
  bookingFilters.status,
  bookingFilters.payment,
]

const COLUMNS: DataTableColumn<Booking>[] = [
  {
    key: 'service',
    header: 'Service',
    render: (booking) => `${booking.categoryName} · ${booking.serviceName}`,
  },
  { key: 'provider', header: 'Provider', render: (booking) => booking.providerBusinessName },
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
  if (booking.canRate) {
    return 'Ready to rate'
  }

  if (booking.status !== 'Accepted') {
    return null
  }

  if (booking.startOtp) {
    return booking.isStartOtpLocked ? 'New start code needed' : 'Start code ready'
  }

  return booking.hasStartWindowClosed ? 'Start window closed' : null
}

export function CustomerBookingsPage() {
  const { token } = useAuth()
  const { bookings, loadError, isLoading, error, statusMessage, statusMessageRef, getActions, dialogProps } =
    useCustomerBookings(token)
  const { hasUnpaidJob: sharedHasUnpaidJob } = useUnpaidJob()
  const hasUnpaidJob = bookings ? hasUnpaidCompletedBooking(bookings) : sharedHasUnpaidJob

  if (!token) {
    return null
  }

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
          <h1>My bookings</h1>
          <p>
            Open a booking to see its start code and share it only when the provider arrives. After the job, pay
            the provider offline and rate the service once payment is confirmed.
          </p>
        </div>
        {hasUnpaidJob ? null : <RequestServiceLink origin={BOOKINGS_ORIGIN} />}
      </section>

      {hasUnpaidJob ? (
        <p className="dashboard-alert dashboard-alert-warning" role="status">
          <span>{UNPAID_JOB_MESSAGE}</span>
        </p>
      ) : null}

      <section className="workspace-card">
        {bookings ? (
          <FilteredDataTable
            filters={BOOKING_FILTERS}
            columns={COLUMNS}
            rows={bookings}
            getRowId={(booking) => booking.id}
            getRowHref={(booking) => `/bookings/${booking.id}`}
            emptyMessage="No provider has accepted one of your requests yet."
            actionsLabel={(booking) => `Actions for ${booking.serviceName}`}
            getRowActions={getActions}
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

      <CustomerBookingDialogs {...dialogProps} />
    </div>
  )
}
