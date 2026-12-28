import { Link } from 'react-router-dom'
import { AdminListPage, type CustomerFilterState } from '../admin/AdminListPage'
import { listAdminCustomers, type AdminCustomer } from '../api/adminDirectoryApi'
import type { DataTableColumn } from '../components/DataTable'
import { statusOptions, type FilterDefinition } from '../components/filters/tableFilters'
import { StatusPill } from '../components/StatusPill'

const filters: FilterDefinition[] = [
  { key: 'name', label: 'Name', type: 'text' },
  { key: 'email', label: 'Email', type: 'text' },
  { key: 'mobile', label: 'Mobile', type: 'text' },
  { key: 'joined', label: 'Joined', type: 'dateRange' },
  { key: 'status', label: 'Status', type: 'select', options: statusOptions(['Active', 'Inactive']) },
]

const columns: DataTableColumn<AdminCustomer>[] = [
  {
    key: 'customer',
    header: 'Customer',
    render: (customer) => (
      <div>
        <strong>{customer.fullName}</strong>
        <p className="field-hint">{customer.email}</p>
      </div>
    ),
  },
  { key: 'mobile', header: 'Mobile', render: (customer) => customer.mobileNumber || '—' },
  { key: 'joined', header: 'Joined', render: (customer) => formatJoinDate(customer.joinedAtUtc) },
  {
    key: 'requests',
    header: 'Requests',
    align: 'right',
    render: (customer) => (
      <ActivityLink customer={customer} count={customer.requestCount} path="/admin/requests" noun="requests" />
    ),
  },
  {
    key: 'bookings',
    header: 'Bookings',
    align: 'right',
    render: (customer) => (
      <ActivityLink customer={customer} count={customer.bookingCount} path="/admin/bookings" noun="bookings" />
    ),
  },
  {
    key: 'status',
    header: 'Status',
    render: (customer) => <StatusPill status={customer.isActive ? 'Active' : 'Inactive'} />,
  },
]

export function AdminCustomersPage() {
  return (
    <AdminListPage
      title="Customers"
      description="See every customer account and how often they request and book services."
      noun="customers"
      filters={filters}
      loadList={listAdminCustomers}
      columns={columns}
      getRowId={(customer) => customer.id}
    />
  )
}

function ActivityLink({
  customer,
  count,
  path,
  noun,
}: {
  customer: AdminCustomer
  count: number
  path: string
  noun: string
}) {
  if (count === 0) {
    return 0
  }

  const state: CustomerFilterState = { customerName: customer.fullName }
  return (
    <Link
      to={`${path}?customerId=${encodeURIComponent(customer.id)}`}
      state={state}
      aria-label={`View ${noun} for ${customer.fullName} (${count})`}
    >
      {count}
    </Link>
  )
}

function formatJoinDate(value: string): string {
  return new Date(value).toLocaleDateString('en-IN', { day: 'numeric', month: 'short', year: 'numeric' })
}
