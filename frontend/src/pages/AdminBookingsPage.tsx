import { Link } from 'react-router-dom'
import { AdminListPage } from '../admin/AdminListPage'
import { listAdminBookings, type AdminBooking } from '../api/adminDirectoryApi'
import type { DataTableColumn } from '../components/DataTable'
import { BOOKING_STATUS_OPTIONS, PAYMENT_STATUS_OPTIONS } from '../components/filters/bookingFilters'
import type { FilterDefinition } from '../components/filters/tableFilters'
import { StatusPill } from '../components/StatusPill'
import { formatLocalDateTime } from '../customers/formatServiceRequest'
import { formatRupees } from '../shared/formatInr'

const filters: FilterDefinition[] = [
  { key: 'service', label: 'Service', type: 'text' },
  { key: 'customer', label: 'Customer', type: 'text' },
  { key: 'provider', label: 'Provider', type: 'text' },
  { key: 'address', label: 'Address', type: 'text' },
  { key: 'slot', label: 'Slot', type: 'dateRange' },
  { key: 'status', label: 'Status', type: 'select', options: BOOKING_STATUS_OPTIONS },
  { key: 'paymentStatus', label: 'Payment', type: 'select', options: PAYMENT_STATUS_OPTIONS },
]

const columns: DataTableColumn<AdminBooking>[] = [
  {
    key: 'service',
    header: 'Job',
    render: (booking) => (
      <div>
        <strong>
          {booking.categoryName} · {booking.serviceName}
        </strong>
        <p className="field-hint">{booking.address}</p>
      </div>
    ),
  },
  { key: 'customer', header: 'Customer', render: (booking) => booking.customerName },
  {
    key: 'provider',
    header: 'Provider',
    render: (booking) => <Link to={`/providers/${booking.providerProfileId}`}>{booking.providerBusinessName}</Link>,
  },
  { key: 'slot', header: 'Slot', render: (booking) => formatLocalDateTime(booking.slotStart) },
  { key: 'price', header: 'Price', align: 'right', render: (booking) => formatRupees(booking.price) },
  { key: 'status', header: 'Status', render: (booking) => <StatusPill status={booking.status} /> },
  {
    key: 'payment',
    header: 'Payment',
    render: (booking) => (booking.paymentStatus ? <StatusPill status={booking.paymentStatus} /> : '—'),
  },
]

export function AdminBookingsPage() {
  return (
    <AdminListPage
      title="Bookings"
      description="Review every booking on the platform, including cancelled jobs and payment status."
      noun="bookings"
      filters={filters}
      loadList={listAdminBookings}
      columns={columns}
      getRowId={(booking) => booking.id}
      getCustomerName={(booking) => booking.customerName}
    />
  )
}
