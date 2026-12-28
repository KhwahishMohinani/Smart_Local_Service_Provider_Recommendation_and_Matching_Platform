import { Link } from 'react-router-dom'
import { AdminListPage } from '../admin/AdminListPage'
import { listAdminRequests, type AdminServiceRequest } from '../api/adminDirectoryApi'
import type { DataTableColumn } from '../components/DataTable'
import { REQUEST_STATUS_OPTIONS } from '../components/filters/bookingFilters'
import type { FilterDefinition } from '../components/filters/tableFilters'
import { StatusPill } from '../components/StatusPill'
import { formatPreferredSlot } from '../customers/formatServiceRequest'
import { formatRupees } from '../shared/formatInr'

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
    render: (request) => (
      <div>
        <strong>
          {request.categoryName} · {request.serviceName}
        </strong>
        <p className="field-hint">{request.description}</p>
      </div>
    ),
  },
  {
    key: 'customer',
    header: 'Customer',
    render: (request) => (
      <div>
        {request.customerName}
        <p className="field-hint">{request.address}</p>
      </div>
    ),
  },
  {
    key: 'slot',
    header: 'Preferred slot',
    render: (request) => formatPreferredSlot(request.preferredDate, request.preferredTime),
  },
  {
    key: 'price',
    header: 'Price',
    align: 'right',
    render: (request) => formatRupees(request.customerPrice),
  },
  {
    key: 'provider',
    header: 'Provider',
    render: (request) =>
      request.providerProfileId ? (
        <Link to={`/providers/${request.providerProfileId}`}>{request.providerBusinessName}</Link>
      ) : (
        '—'
      ),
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
      getCustomerName={(request) => request.customerName}
    />
  )
}
