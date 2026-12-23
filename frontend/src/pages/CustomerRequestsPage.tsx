import { useEffect, useState } from 'react'
import { Link, useLocation, useNavigate } from 'react-router-dom'
import { cancelServiceRequest, getOwnServiceRequests, type ServiceRequest } from '../api/serviceRequestApi'
import { useAuth } from '../auth/useAuth'
import { ConfirmDialog } from '../components/ConfirmDialog'
import { DataTable, type DataTableColumn } from '../components/DataTable'
import { StatusPill } from '../components/StatusPill'
import { formatInr, formatPreferredSlot, isOpenRequest } from '../customers/formatServiceRequest'

interface RequestsLocationState {
  statusMessage?: string
}

export function CustomerRequestsPage() {
  const { token } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()
  const [requests, setRequests] = useState<ServiceRequest[]>([])
  const [requestPendingCancel, setRequestPendingCancel] = useState<ServiceRequest | null>(null)
  const [error, setError] = useState('')
  const [statusMessage, setStatusMessage] = useState(
    (location.state as RequestsLocationState | null)?.statusMessage ?? '',
  )
  const [isLoading, setIsLoading] = useState(true)
  const [isSaving, setIsSaving] = useState(false)

  useEffect(() => {
    if (!token) {
      return
    }

    let isMounted = true

    async function loadRequests() {
      if (!token) {
        return
      }

      try {
        const loadedRequests = await getOwnServiceRequests(token)
        if (isMounted) {
          setRequests(loadedRequests)
        }
      } catch (loadError) {
        if (isMounted) {
          setError(loadError instanceof Error ? loadError.message : 'Unable to load your requests.')
        }
      } finally {
        if (isMounted) {
          setIsLoading(false)
        }
      }
    }

    void loadRequests()
    return () => {
      isMounted = false
    }
  }, [token])

  if (!token) {
    return null
  }

  async function handleCancelRequest() {
    if (!token || !requestPendingCancel) {
      return
    }

    setError('')
    setStatusMessage('')
    setIsSaving(true)

    try {
      await cancelServiceRequest(token, requestPendingCancel.id)
      setRequests(await getOwnServiceRequests(token))
      setStatusMessage('Request cancelled.')
      setRequestPendingCancel(null)
    } catch (cancelError) {
      setError(cancelError instanceof Error ? cancelError.message : 'The request could not be cancelled.')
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
      key: 'budget',
      header: 'Budget',
      align: 'right',
      render: (request) => (request.budget === null ? '—' : `₹${formatInr(request.budget)}`),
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
          emptyMessage="You have not submitted a service request yet."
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
