import { ArrowLeft, CalendarCheck, Eye, EyeOff, FileText, MapPin, Radar, Star, Wrench } from 'lucide-react'
import { useEffect, useState, type ReactNode } from 'react'
import { Link, useParams } from 'react-router-dom'
import { ApiError } from '../api/http'
import {
  downloadAdminIdentityDocument,
  downloadAdminRevisionDocument,
  getAdminProvider,
  updateProviderVerification,
  type ProviderOfferedService,
  type ProviderProfile,
  type ProviderVerificationEvent,
} from '../api/providerApi'
import { DataTable, type DataTableColumn } from '../components/DataTable'
import { RejectProviderDialog } from '../components/RejectProviderDialog'
import { StatusPill } from '../components/StatusPill'
import { useAuth } from '../auth/useAuth'
import { DashboardPanel } from '../dashboard/DashboardPanel'
import { StatCard, StatCardGrid } from '../dashboard/StatCard'
import { formatReviewDate, hasPendingRevision, isSameText } from '../providers/providerReview'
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
  const [isRejecting, setIsRejecting] = useState(false)
  const [rejectError, setRejectError] = useState('')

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

  async function handleViewIdentityDocument(download = downloadAdminIdentityDocument) {
    if (!token || !profile) {
      return
    }

    setError('')
    try {
      const document = await download(token, profile.id)
      openBlobInNewTab(document.blob)
    } catch (viewError) {
      setError(viewError instanceof Error ? viewError.message : 'Unable to open the identity document.')
    }
  }

  async function handleVerification(status: 'Verified' | 'Rejected', reason?: string) {
    if (!token || !profile) {
      return
    }

    const isRevision = hasPendingRevision(profile)
    setError('')
    setRejectError('')
    setStatusMessage('')
    setIsSaving(true)

    try {
      const updatedProfile = await updateProviderVerification(token, profile.id, {
        status,
        profileVersion: profile.profileVersion,
        reason,
      })
      setProfile(updatedProfile)
      setIsRejecting(false)
      const outcome = status === 'Verified' ? 'approved' : 'rejected'
      setStatusMessage(isRevision ? `Profile changes ${outcome}.` : `Service provider marked as ${outcome}.`)
    } catch (actionError) {
      const message = actionError instanceof Error ? actionError.message : 'The request could not be completed.'
      if (actionError instanceof ApiError && actionError.status === 409) {
        setIsRejecting(false)
        setProfile(await getAdminProvider(token, profile.id).catch(() => profile))
        setError(message)
      } else if (status === 'Rejected') {
        setRejectError(message)
      } else {
        setError(message)
      }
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

  const isRevision = hasPendingRevision(profile)
  const isAwaitingReview = isRevision || profile.verificationStatus === 'PendingVerification'

  return (
    <div className="workspace-page">
      <Link className="provider-back-link" to="/providers">
        <ArrowLeft size={16} aria-hidden="true" />
        Service providers
      </Link>

      <section className="workspace-hero">
        <div>
          <p className="eyebrow">Service provider</p>
          <div className="provider-detail-title">
            <h1>{profile.businessName}</h1>
            <StatusPill status={profile.verificationStatus} />
            {isAwaitingReview ? (
              <span className="status-pill status-pill-pending">
                {isRevision ? 'Changes to review' : profile.isResubmission ? 'Resubmitted' : 'New application'}
              </span>
            ) : null}
          </div>
          {profile.description ? <p>{profile.description}</p> : null}
          {isAwaitingReview && profile.submittedAtUtc ? (
            <p className="field-hint">Submitted {formatReviewDate(profile.submittedAtUtc)}</p>
          ) : null}
        </div>
        {isAwaitingReview ? (
          <div className="action-row provider-review-actions">
            <button type="button" disabled={isSaving} onClick={() => void handleVerification('Verified')}>
              {isRevision ? 'Approve changes' : 'Approve'}
            </button>
            <button
              type="button"
              className="secondary-button"
              disabled={isSaving}
              onClick={() => {
                setRejectError('')
                setIsRejecting(true)
              }}
            >
              {isRevision ? 'Reject changes' : 'Reject'}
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

      {isRevision ? (
        <RevisionChanges
          profile={profile}
          onViewDocument={() => void handleViewIdentityDocument(downloadAdminRevisionDocument)}
        />
      ) : null}

      <ProviderStats profile={profile} />

      <div className="provider-detail-columns">
        <DashboardPanel title="Profile">
          <dl className="account-details">
            {profile.account ? (
              <>
                <div>
                  <dt>Name</dt>
                  <dd>{profile.account.fullName}</dd>
                </div>
                <div>
                  <dt>Email</dt>
                  <dd>{profile.account.email}</dd>
                </div>
                <div>
                  <dt>Mobile number</dt>
                  <dd>{profile.account.mobileNumber || 'Not provided'}</dd>
                </div>
              </>
            ) : null}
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

      <VerificationHistory events={profile.verificationHistory ?? []} />

      {isRejecting ? (
        <RejectProviderDialog
          isRevision={isRevision}
          isBusy={isSaving}
          error={rejectError}
          onConfirm={(reason) => void handleVerification('Rejected', reason)}
          onCancel={() => {
            if (!isSaving) {
              setIsRejecting(false)
            }
          }}
        />
      ) : null}
    </div>
  )
}

interface RevisionChange {
  field: string
  before: ReactNode
  after: ReactNode
}

function RevisionChanges({ profile, onViewDocument }: { profile: ProviderProfile; onViewDocument: () => void }) {
  const revision = profile.revision
  if (!revision) {
    return null
  }

  const changes: RevisionChange[] = []
  if (revision.fullName) {
    changes.push({ field: 'Name', before: profile.account?.fullName ?? '—', after: revision.fullName })
  }
  if (!isSameText(profile.businessName, revision.businessName)) {
    changes.push({ field: 'Business name', before: profile.businessName, after: revision.businessName })
  }
  if (!isSameText(profile.address, revision.address)) {
    changes.push({ field: 'Address', before: profile.address, after: revision.address })
  }
  if (
    profile.identityDocumentType !== revision.identityDocumentType ||
    profile.identityDocumentNumber !== revision.identityDocumentNumber
  ) {
    changes.push({
      field: 'Identity proof',
      before: <IdentitySummary type={profile.identityDocumentType} number={profile.identityDocumentNumber} />,
      after: <IdentitySummary type={revision.identityDocumentType} number={revision.identityDocumentNumber} />,
    })
  }
  if (revision.hasNewIdentityDocument) {
    changes.push({
      field: 'Identity document',
      before: profile.identityDocumentFileName ?? '—',
      after: (
        <span className="provider-document">
          <button type="button" className="secondary-button" onClick={onViewDocument}>
            <FileText size={16} aria-hidden="true" />
            View new document
          </button>
          <span className="field-hint">{revision.identityDocumentFileName}</span>
        </span>
      ),
    })
  }
  for (const category of revision.categories) {
    const approved = profile.categories.find((item) => item.categoryId === category.categoryId)
    changes.push({
      field: `${category.categoryName} experience`,
      before: approved ? formatExperience(approved.experienceYears) : 'New category',
      after: formatExperience(category.experienceYears),
    })
  }
  if (revision.services.length > 0) {
    changes.push({
      field: 'New services',
      before: '—',
      after: revision.services.map((service) => `${service.categoryName} · ${service.serviceName}`).join(', '),
    })
  }

  return (
    <DashboardPanel title="Requested changes" subtitle="The approved details stay live until you approve these changes.">
      <div className="rate-card-table-wrap">
        <table className="rate-card-table revision-table">
          <thead>
            <tr>
              <th>Field</th>
              <th>Approved</th>
              <th>Requested</th>
            </tr>
          </thead>
          <tbody>
            {changes.map((change) => (
              <tr key={change.field}>
                <th scope="row">{change.field}</th>
                <td>{change.before}</td>
                <td className="revision-after">{change.after}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </DashboardPanel>
  )
}

function IdentitySummary({ type, number }: { type: string | null; number: string | null }) {
  if (!type || !number) {
    return <>Not submitted</>
  }

  return <IdentityNumber documentType={formatIdentityDocumentType(type)} documentNumber={number} />
}

function VerificationHistory({ events }: { events: ProviderVerificationEvent[] }) {
  return (
    <DashboardPanel title="Verification history">
      {events.length === 0 ? (
        <p className="field-hint">No verification activity yet.</p>
      ) : (
        <ol className="item-list verification-history">
          {events.map((event) => (
            <li key={event.id}>
              <div>
                <strong>
                  {event.action}
                  {event.isRevision ? ' profile changes' : ''}
                </strong>
                <p className="field-hint">
                  {event.actorName} · {formatReviewDate(event.occurredAtUtc)}
                </p>
                {event.reason ? <p>{event.reason}</p> : null}
              </div>
            </li>
          ))}
        </ol>
      )}
    </DashboardPanel>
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

