import { ArrowLeft, CalendarCheck, Eye, EyeOff, FileText, MapPin, Radar, Star, Wrench } from 'lucide-react'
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
import { DashboardPanel } from '../dashboard/DashboardPanel'
import { StatCard, StatCardGrid } from '../dashboard/StatCard'
import { formatAverageRating } from '../shared/formatAverageRating'
import { formatInr } from '../shared/formatInr'
import { openBlobInNewTab } from '../shared/openBlobInNewTab'
import { MAX_STARS } from '../shared/ratingRules'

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
      openBlobInNewTab(document.blob)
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
      <Link className="provider-back-link" to="/providers">
        <ArrowLeft size={16} aria-hidden="true" />
        Service providers
      </Link>

      <section className="workspace-hero provider-detail-hero">
        <div>
          <p className="eyebrow">Service provider</p>
          <div className="provider-detail-title">
            <h1>{profile.businessName}</h1>
            <StatusPill status={profile.verificationStatus} />
          </div>
          {profile.description ? <p>{profile.description}</p> : null}
        </div>
        {profile.verificationStatus === 'PendingVerification' ? (
          <div className="action-row provider-review-actions">
            <button type="button" disabled={isSaving} onClick={() => void handleVerification('Verified')}>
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

      {error ? (
        <p className="dashboard-alert form-error" role="alert">
          {error}
        </p>
      ) : null}
      {statusMessage ? (
        <p className="dashboard-alert status-message" role="status">
          {statusMessage}
        </p>
      ) : null}

      <ProviderStats profile={profile} />

      <div className="provider-detail-columns">
        <DashboardPanel title="Profile">
          <dl className="account-details">
            <div>
              <dt>Address</dt>
              <dd className="provider-address">
                <MapPin size={16} aria-hidden="true" />
                {profile.address}
              </dd>
            </div>
            <div>
              <dt>Categories</dt>
              <dd>
                {profile.categories.length === 0 ? (
                  'No categories yet'
                ) : (
                  <ul className="provider-category-chips">
                    {profile.categories.map((category) => (
                      <li key={category.categoryId}>
                        {category.categoryName}
                        <span>{formatExperience(category.experienceYears)}</span>
                      </li>
                    ))}
                  </ul>
                )}
              </dd>
            </div>
          </dl>
        </DashboardPanel>

        <DashboardPanel title="Verification">
          <dl className="account-details">
            <div>
              <dt>Identity proof</dt>
              <dd>
                {profile.identityDocumentType && profile.identityDocumentNumber ? (
                  <IdentityNumber
                    key={profile.id}
                    documentType={formatIdentityDocumentType(profile.identityDocumentType)}
                    documentNumber={profile.identityDocumentNumber}
                  />
                ) : (
                  'Not submitted'
                )}
              </dd>
            </div>
            {profile.identityDocumentFileName ? (
              <div>
                <dt>Document</dt>
                <dd className="provider-document">
                  <button
                    type="button"
                    className="secondary-button"
                    onClick={() => void handleViewIdentityDocument()}
                  >
                    <FileText size={16} aria-hidden="true" />
                    View document
                  </button>
                  <span className="field-hint">{profile.identityDocumentFileName}</span>
                </dd>
              </div>
            ) : null}
            <div>
              <dt>Rate card</dt>
              <dd>
                {profile.rateCardAcceptedAtUtc
                  ? `Accepted on ${formatUtcDate(profile.rateCardAcceptedAtUtc)}`
                  : 'Not accepted yet'}
              </dd>
            </div>
          </dl>
        </DashboardPanel>
      </div>

      <section className="workspace-card">
        <h2>Offered services</h2>
        <DataTable
          columns={serviceColumns}
          rows={profile.services}
          getRowId={(service) => service.id}
          emptyMessage="This provider has not added services yet."
        />
      </section>
    </div>
  )
}

function ProviderStats({ profile }: { profile: ProviderProfile }) {
  const isRated = profile.averageRating > 0

  return (
    <StatCardGrid>
      <StatCard
        icon={Star}
        tone="amber"
        label="Average rating"
        value={isRated ? formatAverageRating(profile.averageRating) : '—'}
        detail={isRated ? `Out of ${MAX_STARS}` : 'No ratings yet'}
      />
      <StatCard
        icon={CalendarCheck}
        tone={profile.isAvailable ? 'green' : 'red'}
        label="Availability"
        value={profile.isAvailable ? 'Available' : 'Unavailable'}
      />
      <StatCard icon={Radar} tone="accent" label="Service radius" value={`${profile.serviceRadiusKm} km`} />
      <StatCard icon={Wrench} tone="green" label="Offered services" value={profile.services.length} />
    </StatCardGrid>
  )
}

function IdentityNumber({ documentType, documentNumber }: { documentType: string; documentNumber: string }) {
  const [isRevealed, setIsRevealed] = useState(false)
  const ToggleIcon = isRevealed ? EyeOff : Eye

  return (
    <span className="provider-identity">
      <span>{documentType}</span>
      <span className="provider-identity-number">
        {isRevealed ? documentNumber : maskDocumentNumber(documentNumber)}
        <button
          type="button"
          className="text-button"
          aria-label={isRevealed ? 'Hide document number' : 'Show document number'}
          onClick={() => setIsRevealed((current) => !current)}
        >
          <ToggleIcon size={16} aria-hidden="true" />
          {isRevealed ? 'Hide' : 'Show'}
        </button>
      </span>
    </span>
  )
}

function maskDocumentNumber(documentNumber: string): string {
  const visibleCount = documentNumber.length > 4 ? 4 : 0
  const maskedCount = documentNumber.length - visibleCount
  const masked = 'X'.repeat(maskedCount) + documentNumber.slice(maskedCount)
  return masked.replace(/(.{4})(?=.)/g, '$1 ')
}

function formatExperience(years: number): string {
  return `${years} ${years === 1 ? 'yr' : 'yrs'}`
}

function formatUtcDate(value: string): string {
  const hasZone = /(Z|[+-]\d{2}:\d{2})$/.test(value)
  return new Date(hasZone ? value : `${value}Z`).toLocaleDateString('en-IN', {
    day: 'numeric',
    month: 'short',
    year: 'numeric',
  })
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

