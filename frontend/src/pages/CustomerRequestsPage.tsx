import { useState } from 'react'
import { Link, useLocation, useNavigate } from 'react-router-dom'
import { cancelServiceRequest, type ServiceRequest } from '../api/serviceRequestApi'
import { useAuth } from '../auth/useAuth'
import { ConfirmDialog } from '../components/ConfirmDialog'
import type { DataTableColumn } from '../components/DataTable'
import { describeService, PAYMENT_STATUS_OPTIONS, REQUEST_STATUS_OPTIONS } from '../components/filters/bookingFilters'
import { FilteredDataTable } from '../components/filters/FilteredDataTable'
import type { RowFilter } from '../components/filters/tableFilters'
import { RequestServiceLink } from '../components/RequestServiceLink'
import { StatusPill } from '../components/StatusPill'
import {
  formatPreferredSlot,
  isChangeableRequest,
  isExpiredRequest,
} from '../customers/formatServiceRequest'
import { requestFormState, REQUESTS_ORIGIN } from '../customers/requestFormOrigin'
import { UNPAID_JOB_MESSAGE } from '../customers/unpaidJob'
import { useHasUnpaidCompletedBooking } from '../customers/useHasUnpaidCompletedBooking'
import { useOwnServiceRequests } from '../customers/useOwnServiceRequests'
import { formatInr } from '../shared/formatInr'

const REQUEST_REFRESH_MS = 15_000

const REQUEST_FILTERS: RowFilter<ServiceRequest>[] = [
  { key: 'service', label: 'Service', type: 'text', getValue: describeService },
  { key: 'provider', label: 'Provider', type: 'text', getValue: (request) => request.matchedProvider?.businessName },
  { key: 'address', label: 'Address', type: 'text', getValue: (request) => request.address },
  { key: 'slot', label: 'Preferred slot', type: 'dateRange', getValue: (request) => request.preferredDate },
  {
    key: 'status',
    label: 'Status',
    type: 'select',
    options: REQUEST_STATUS_OPTIONS,
    getValue: (request) => request.status,
  },
  {
    key: 'paymentStatus',
    label: 'Payment',
    type: 'select',
    options: PAYMENT_STATUS_OPTIONS,
    getValue: (request) => request.matchedProvider?.paymentStatus,
  },
]

interface RequestsLocationState {
  statusMessage?: string
}

export function CustomerRequestsPage() {
  const { token } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()
  const {
    requests,
    error: loadError,
    isLoading,
    refresh,
  } = useOwnServiceRequests(token, (current) =>
    current?.some((request) => request.status === 'Matching' || request.status === 'Booked')
      ? REQUEST_REFRESH_MS
      : undefined,
  )
  const hasUnpaidJob = useHasUnpaidCompletedBooking()
  const [requestPendingCancel, setRequestPendingCancel] = useState<ServiceRequest | null>(null)
  const [cancelError, setCancelError] = useState('')
  const [statusMessage, setStatusMessage] = useState(
    (location.state as RequestsLocationState | null)?.statusMessage ?? '',
  )
  const [isSaving, setIsSaving] = useState(false)
  const error = cancelError || loadError

  if (!token) {
    return null
  }

  async function handleCancelRequest() {
    if (!token || !requestPendingCancel) {
      return
    }

    setCancelError('')
    setStatusMessage('')
    setIsSaving(true)

    try {
      await cancelServiceRequest(token, requestPendingCancel.id)
      await refresh()
      setStatusMessage('Request cancelled.')
      setRequestPendingCancel(null)
    } catch (caughtError) {
      setCancelError(caughtError instanceof Error ? caughtError.message : 'The request could not be cancelled.')
    } finally {
      setIsSaving(false)
    }
  }

  const columns: DataTableColumn<ServiceRequest>[] = [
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
    { key: 'address', header: 'Address', render: (request) => request.address },
    {
      key: 'slot',
      header: 'Preferred slot',
      render: (request) => formatPreferredSlot(request.preferredDate, request.preferredTime),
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
      render: (request) => request.matchedProvider?.businessName ?? '—',
    },
    {
      key: 'status',
      header: 'Status',
      render: (request) => <StatusPill status={request.status} />,
    },
    {
      key: 'job',
      header: 'Job',
      render: (request) =>
        request.matchedProvider ? (
          <StatusPill status={request.matchedProvider.bookingStatus} />
        ) : (
          <span className="field-hint">—</span>
        ),
    },
    {
      key: 'payment',
      header: 'Payment',
      render: (request) =>
        request.matchedProvider?.paymentStatus ? (
          <StatusPill status={request.matchedProvider.paymentStatus} />
        ) : (
          <span className="field-hint">—</span>
        ),
    },
  ]

  if (isLoading) {
    return (
      <section className="workspace-card">
        <p>Loading requests...</p>
      </section>
    )
  }

  return (
    <div className="workspace-page">
      <section className="workspace-hero">
        <div>
          <h1>My requests</h1>
          <p>
            Track matching for each request. You can edit or cancel a request until a provider accepts it or its
            time slot passes.
          </p>
        </div>
        {hasUnpaidJob ? (
          <Link className="secondary-link" to="/bookings">
            View unpaid job
          </Link>
        ) : (
          <RequestServiceLink origin={REQUESTS_ORIGIN} />
        )}
      </section>

      {hasUnpaidJob ? (
        <section className="workspace-card">
          <p className="form-error" role="status">
            {UNPAID_JOB_MESSAGE}
          </p>
        </section>
      ) : null}

      <section className="workspace-card">
        <FilteredDataTable
          filters={REQUEST_FILTERS}
          columns={columns}
          rows={requests}
          getRowId={(request) => request.id}
          emptyMessage={error ? '' : 'You have not submitted a service request yet.'}
          actionsLabel={(request) => `Actions for ${request.serviceName}`}
          getRowActions={(request) => [
            {
              id: 'status',
              label: 'View status',
              onSelect: () => navigate(`/requests/${request.id}`),
            },
            ...(isChangeableRequest(request.status)
              ? [
                  {
                    id: 'edit',
                    label: 'Edit',
                    onSelect: () => navigate(`/requests/${request.id}/edit`),
                  },
                  {
                    id: 'cancel',
                    label: 'Cancel',
                    tone: 'danger' as const,
                    onSelect: () => setRequestPendingCancel(request),
                  },
                ]
              : []),
            ...(isExpiredRequest(request.status) && !hasUnpaidJob
              ? [
                  {
                    id: 'request-again',
                    label: 'Request again',
                    onSelect: () =>
                      navigate(`/requests/new?copyFrom=${request.id}`, { state: requestFormState(REQUESTS_ORIGIN) }),
                  },
                ]
              : []),
          ]}
        />
        {error ? <p className="form-error" role="alert">{error}</p> : null}
        {statusMessage ? <p className="status-message">{statusMessage}</p> : null}
      </section>

      {requestPendingCancel ? (
        <ConfirmDialog
          title="Cancel this request?"
          message={`${requestPendingCancel.serviceName} will be marked cancelled and providers will stop receiving it.`}
          confirmLabel="Cancel request"
          cancelLabel="Keep request"
          isBusy={isSaving}
          onConfirm={() => void handleCancelRequest()}
          onCancel={() => setRequestPendingCancel(null)}
        />
      ) : null}
    </div>
  )
}
