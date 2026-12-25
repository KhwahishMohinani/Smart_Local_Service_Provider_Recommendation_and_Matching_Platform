import { useState } from 'react'
import { Link, useLocation, useNavigate } from 'react-router-dom'
import { cancelServiceRequest, type ServiceRequest } from '../api/serviceRequestApi'
import { useAuth } from '../auth/useAuth'
import { ConfirmDialog } from '../components/ConfirmDialog'
import { DataTable, type DataTableColumn } from '../components/DataTable'
import { StatusPill } from '../components/StatusPill'
import { formatPreferredSlot, isOpenRequest } from '../customers/formatServiceRequest'
import { useOwnServiceRequests } from '../customers/useOwnServiceRequests'
import { formatInr } from '../shared/formatInr'

interface RequestsLocationState {
  statusMessage?: string
}

export function CustomerRequestsPage() {
  const { token } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()
  const { requests, error: loadError, isLoading, refresh } = useOwnServiceRequests(token)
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
      key: 'status',
      header: 'Status',
      render: (request) => <StatusPill status={request.status} />,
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
          <p className="eyebrow">Customer</p>
          <h1>My requests</h1>
          <p>Review open requests, edit them while they are still open, or cancel a request you no longer need.</p>
        </div>
        <Link className="primary-link" to="/requests/new">
          Request a service
        </Link>
      </section>

      <section className="workspace-card">
        <DataTable
          columns={columns}
          rows={requests}
          getRowId={(request) => request.id}
          emptyMessage={error ? '' : 'You have not submitted a service request yet.'}
          actionsLabel={(request) => `Actions for ${request.serviceName}`}
          getRowActions={(request) =>
            isOpenRequest(request.status)
              ? [
                  {
                    id: 'recommendations',
                    label: 'View recommendations',
                    onSelect: () => navigate(`/requests/${request.id}/recommendations`),
                  },
                  {
                    id: 'edit',
                    label: 'Edit',
                    onSelect: () => navigate(`/requests/${request.id}/edit`),
                  },
                  {
                    id: 'cancel',
                    label: 'Cancel',
                    tone: 'danger',
                    onSelect: () => setRequestPendingCancel(request),
                  },
                ]
              : []
          }
        />
        {error ? <p className="form-error" role="alert">{error}</p> : null}
        {statusMessage ? <p className="status-message">{statusMessage}</p> : null}
      </section>

      {requestPendingCancel ? (
        <ConfirmDialog
          title="Cancel this request?"
          message={`${requestPendingCancel.serviceName} will be marked cancelled and can no longer be edited.`}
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
