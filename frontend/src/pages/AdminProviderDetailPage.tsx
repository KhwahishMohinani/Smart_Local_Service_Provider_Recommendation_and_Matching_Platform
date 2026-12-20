import { useEffect, useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import {
  downloadAdminIdentityDocument,
  getAdminProvider,
  updateProviderVerification,
  type ProviderOfferedService,
  type ProviderProfile,
} from '../api/providerApi'
import { DataTable, type DataTableColumn } from '../components/DataTable'
import { StatusPill } from '../components/StatusPill'
import { useAuth } from '../auth/useAuth'

export function AdminProviderDetailPage() {
  const { token } = useAuth()
  const { providerId } = useParams()
  const parsedProviderId = Number(providerId)
  const [profile, setProfile] = useState<ProviderProfile | null>(null)
  const [error, setError] = useState('')
  const [statusMessage, setStatusMessage] = useState('')
  const [isLoading, setIsLoading] = useState(true)
  const [isSaving, setIsSaving] = useState(false)

  useEffect(() => {
    let isMounted = true

    async function loadProvider() {
      if (!token || !Number.isInteger(parsedProviderId) || parsedProviderId <= 0) {
        setError('The service provider was not found.')
        setIsLoading(false)
        return
      }

      try {
        const loadedProfile = await getAdminProvider(token, parsedProviderId)
        if (!isMounted) {
          return
        }

        setProfile(loadedProfile)
      } catch (loadError) {
        if (isMounted) {
          setError(loadError instanceof Error ? loadError.message : 'Unable to load this service provider.')
        }
      } finally {
        if (isMounted) {
          setIsLoading(false)
        }
      }
    }

    void loadProvider()
    return () => {
      isMounted = false
    }
  }, [parsedProviderId, token])

  async function handleViewIdentityDocument() {
    if (!token || !profile) {
      return
    }

    setError('')
    try {
      const document = await downloadAdminIdentityDocument(token, profile.id)
      const url = URL.createObjectURL(document.blob)
      const link = window.document.createElement('a')
      link.href = url
      link.target = '_blank'
      link.rel = 'noopener noreferrer'
      link.click()
    } catch (viewError) {
      setError(viewError instanceof Error ? viewError.message : 'Unable to open the identity document.')
    }
  }

  async function handleVerification(status: 'Verified' | 'Rejected') {
    if (!token || !profile) {
      return
    }

    setError('')
    setStatusMessage('')
    setIsSaving(true)

    try {
      const updatedProfile = await updateProviderVerification(token, profile.id, status)
      setProfile(updatedProfile)
      setStatusMessage(`Service provider marked as ${status === 'Verified' ? 'approved' : status.toLowerCase()}.`)
    } catch (actionError) {
      setError(actionError instanceof Error ? actionError.message : 'The request could not be completed.')
    } finally {
      setIsSaving(false)
    }
  }

  const serviceColumns: DataTableColumn<ProviderOfferedService>[] = [
    {
      key: 'service',
      header: 'Service',
      render: (service) => `${service.categoryName} · ${service.serviceName}`,
    },
    {
      key: 'price',
      header: 'Customer price',
      align: 'right',
      render: (service) => `₹${formatInr(service.customerPrice)}`,
    },
    {
      key: 'takeHome',
      header: 'Take-home',
      align: 'right',
      render: (service) => `₹${formatInr(service.partnerTakeHome)}`,
    },
  ]

  if (!token) {
    return null
  }

  if (isLoading) {
    return (
      <section className="workspace-card">
        <p>Loading service provider...</p>
      </section>
    )
  }

  if (!profile) {
    return (
      <div className="workspace-page">
        <section className="workspace-card">
          <p className="form-error" role="alert">{error || 'The service provider was not found.'}</p>
          <Link className="secondary-link" to="/providers">
            Back to service providers
          </Link>
        </section>
      </div>
    )
  }

  return (
    <div className="workspace-page">
      <section className="workspace-hero">
        <div>
          <p className="eyebrow">Admin</p>
          <h1>{profile.businessName}</h1>
          <p>{profile.description}</p>
        </div>
        <StatusPill status={profile.verificationStatus} />
      </section>

      <section className="workspace-card">
        <Link className="secondary-link" to="/providers">
          Back to service providers
        </Link>
        <dl className="account-details">
          <div>
            <dt>Address</dt>
            <dd>{profile.address}</dd>
          </div>
          <div>
            <dt>Service radius</dt>
            <dd>{profile.serviceRadiusKm} km</dd>
          </div>
          <div>
            <dt>Availability</dt>
            <dd>{profile.isAvailable ? 'Available' : 'Unavailable'}</dd>
          </div>
          <div>
            <dt>Identity proof</dt>
            <dd>
              {profile.identityDocumentType && profile.identityDocumentNumber
                ? `${formatIdentityDocumentType(profile.identityDocumentType)} · ${profile.identityDocumentNumber}`
                : 'Not submitted'}
              {profile.identityDocumentFileName ? (
                <>
                  {' '}
                  <button
                    type="button"
                    className="text-button"
                    onClick={() => void handleViewIdentityDocument()}
                  >
                    View {profile.identityDocumentFileName}
                  </button>
                </>
              ) : null}
            </dd>
          </div>
          <div>
            <dt>Average rating</dt>
            <dd>{profile.averageRating}</dd>
          </div>
          <div>
            <dt>Categories</dt>
            <dd>
              {profile.categories.length === 0
                ? 'No categories yet'
                : profile.categories
                    .map((category) => `${category.categoryName} (${category.experienceYears} yrs)`)
                    .join(', ')}
            </dd>
          </div>
        </dl>

        {profile.verificationStatus === 'PendingVerification' ? (
          <div className="action-row provider-review-actions">
            <button
              type="button"
              disabled={isSaving}
              onClick={() => void handleVerification('Verified')}
            >
              Approve
            </button>
            <button
              type="button"
              className="secondary-button"
              disabled={isSaving}
              onClick={() => void handleVerification('Rejected')}
            >
              Reject
            </button>
          </div>
        ) : null}
      </section>

      <section className="workspace-card">
        <h2>Offered services</h2>
        <DataTable
          columns={serviceColumns}
          rows={profile.services}
          getRowId={(service) => service.id}
          emptyMessage="This provider has not added services yet."
        />
      </section>

      {error ? <p className="form-error" role="alert">{error}</p> : null}
      {statusMessage ? <p className="status-message">{statusMessage}</p> : null}
    </div>
  )
}

function formatIdentityDocumentType(documentType: string): string {
  if (documentType === 'DrivingLicence') {
    return 'Driving licence'
  }

  if (documentType === 'Aadhaar') {
    return 'Aadhaar card'
  }

  return documentType
}

function formatInr(amount: number): string {
  return amount.toLocaleString('en-IN', { minimumFractionDigits: 0, maximumFractionDigits: 2 })
}
