import { AdminListPage } from '../admin/AdminListPage'
import { listAdminRequests, type AdminServiceRequest } from '../api/adminDirectoryApi'
import type { DataTableColumn } from '../components/DataTable'
import { REQUEST_STATUS_OPTIONS } from '../components/filters/bookingFilters'
import type { FilterDefinition } from '../components/filters/tableFilters'
import { SlotCell } from '../components/SlotCell'
import { StatusPill } from '../components/StatusPill'
import { formatInr } from '../shared/formatInr'

const filters: FilterDefinition[] = [
  { key: 'service', label: 'Service', type: 'text' },
  { key: 'customer', label: 'Customer', type: 'text' },
  { key: 'provider', label: 'Provider', type: 'text' },
  { key: 'address', label: 'Address', type: 'text' },
  { key: 'slot', label: 'Preferred slot', type: 'dateRange' },
  { key: 'status', label: 'Status', type: 'select', options: REQUEST_STATUS_OPTIONS },
]

const columns: DataTableColumn<AdminServiceRequest>[] = [
  {
    key: 'service',
    header: 'Service',
    render: (request) => `${request.categoryName} · ${request.serviceName}`,
  },
  { key: 'customer', header: 'Customer', render: (request) => request.customerName },
  {
    key: 'slot',
    header: 'Preferred slot',
    render: (request) => <SlotCell value={`${request.preferredDate}T${request.preferredTime}`} />,
  },
  {
    key: 'price',
    header: 'Price',
    align: 'right',
    render: (request) => `₹${formatInr(request.customerPrice)}`,
  },
  {
    key: 'provider',
    header: 'Provider',
    render: (request) => request.providerBusinessName ?? '—',
  },
  { key: 'status', header: 'Status', render: (request) => <StatusPill status={request.status} /> },
]

export function AdminRequestsPage() {
  return (
    <AdminListPage
      title="Requests"
      description="Review every service request customers have sent and whether a provider was matched."
      noun="requests"
      filters={filters}
      loadList={listAdminRequests}
      columns={columns}
      getRowId={(request) => request.id}
      getRowHref={(request) => `/admin/requests/${request.id}`}
      getCustomerName={(request) => request.customerName}
    />
  )
}
