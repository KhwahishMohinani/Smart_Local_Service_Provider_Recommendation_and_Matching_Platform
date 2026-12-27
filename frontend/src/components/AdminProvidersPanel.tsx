import { useEffect, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import {
  listAdminProviders,
  updateProviderVerification,
  type AdminProviderSummary,
} from '../api/providerApi'
import { ConfirmDialog } from './ConfirmDialog'
import type { DataTableColumn } from './DataTable'
import { FilteredDataTable } from './filters/FilteredDataTable'
import { statusOptions, type RowFilter } from './filters/tableFilters'
import type { RowAction } from './RowActionsMenu'
import { StatusPill } from './StatusPill'

const PROVIDER_FILTERS: RowFilter<AdminProviderSummary>[] = [
  { key: 'name', label: 'Name', type: 'text', getValue: (provider) => provider.businessName },
  { key: 'address', label: 'Address', type: 'text', getValue: (provider) => provider.address },
  {
    key: 'status',
    label: 'Status',
    type: 'select',
    options: statusOptions(['Draft', 'PendingVerification', 'Verified', 'Rejected', 'Suspended']),
    getValue: (provider) => provider.verificationStatus,
  },
]

interface AdminProvidersPanelProps {
  token: string
}

export function AdminProvidersPanel({ token }: AdminProvidersPanelProps) {
  const navigate = useNavigate()
  const [providers, setProviders] = useState<AdminProviderSummary[]>([])
  const [error, setError] = useState('')
  const [statusMessage, setStatusMessage] = useState('')
  const [isLoading, setIsLoading] = useState(true)
  const [isSaving, setIsSaving] = useState(false)
  const [providerToSuspend, setProviderToSuspend] = useState<AdminProviderSummary | null>(null)

  useEffect(() => {
    let isMounted = true

    async function loadProviders() {
      try {
        const loadedProviders = await listAdminProviders(token)
        if (!isMounted) {
          return
        }

        setProviders(loadedProviders)
      } catch (loadError) {
        if (isMounted) {
          setError(loadError instanceof Error ? loadError.message : 'Unable to load service providers.')
        }
      } finally {
        if (isMounted) {
          setIsLoading(false)
        }
      }
    }

    void loadProviders()
    return () => {
      isMounted = false
    }
  }, [token])

  async function handleSuspend() {
    if (!providerToSuspend) {
      return
    }

    setError('')
    setStatusMessage('')
    setIsSaving(true)

    try {
      const updatedProfile = await updateProviderVerification(token, providerToSuspend.id, 'Suspended')
      setProviders((current) =>
        current.map((item) =>
          item.id === updatedProfile.id
            ? { ...item, verificationStatus: updatedProfile.verificationStatus, isActive: updatedProfile.isActive }
            : item,
        ),
      )
      setStatusMessage(`${providerToSuspend.businessName} is suspended.`)
      setProviderToSuspend(null)
    } catch (suspendError) {
      setError(suspendError instanceof Error ? suspendError.message : 'The service provider could not be suspended.')
    } finally {
      setIsSaving(false)
    }
  }

  const columns: DataTableColumn<AdminProviderSummary>[] = [
    { key: 'name', header: 'Service provider', render: (provider) => provider.businessName },
    { key: 'address', header: 'Address', render: (provider) => provider.address },
    {
      key: 'status',
      header: 'Status',
      render: (provider) => <StatusPill status={provider.verificationStatus} />,
    },
    {
      key: 'services',
      header: 'Services',
      align: 'right',
      render: (provider) => String(provider.offeredServiceCount),
    },
  ]

  if (isLoading) {
    return (
      <section className="workspace-card">
        <p>Loading service providers...</p>
      </section>
    )
  }

  return (
    <>
      <section className="workspace-card">
        <FilteredDataTable
          filters={PROVIDER_FILTERS}
          columns={columns}
          rows={providers}
          getRowId={(provider) => provider.id}
          emptyMessage="No service provider profiles yet."
          actionsLabel={(provider) => `Actions for ${provider.businessName}`}
          getRowActions={(provider) => {
            const actions: RowAction[] = [
              {
                id: 'view',
                label: 'View',
                onSelect: () => navigate(`/providers/${provider.id}`),
              },
            ]

            if (!isSaving && canSuspendProvider(provider.verificationStatus)) {
              actions.push({
                id: 'suspend',
                label: 'Suspend',
                tone: 'danger',
                onSelect: () => setProviderToSuspend(provider),
              })
            }

            return actions
          }}
        />
      </section>

      {error ? <p className="form-error" role="alert">{error}</p> : null}
      {statusMessage ? <p className="status-message">{statusMessage}</p> : null}
      {providerToSuspend ? (
        <ConfirmDialog
          title={`Suspend ${providerToSuspend.businessName}?`}
          message="They will not appear for new customer requests."
          confirmLabel="Suspend"
          isBusy={isSaving}
          onConfirm={() => void handleSuspend()}
          onCancel={() => {
            if (!isSaving) {
              setProviderToSuspend(null)
            }
          }}
        />
      ) : null}
    </>
  )
}

function canSuspendProvider(status: string): boolean {
  return status === 'PendingVerification' || status === 'Verified' || status === 'Rejected'
}
