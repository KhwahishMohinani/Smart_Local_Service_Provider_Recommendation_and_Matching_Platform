import { useState } from 'react'
import { Link, useLocation } from 'react-router-dom'
import type { ProviderProfile } from '../api/providerApi'
import { hasDraftRevision, hasPendingRevision, toEditableProfile } from '../providers/providerReview'
import { getProfileSectionPath } from '../providers/providerSetup'
import { ConfirmDialog } from './ConfirmDialog'

interface ProviderReviewBannerProps {
  profile: ProviderProfile | null
  isSaving: boolean
  onSubmit: () => void
  onDiscard: () => Promise<boolean>
  showProfileLink?: boolean
}

export function ProviderReviewBanner({
  profile,
  isSaving,
  onSubmit,
  onDiscard,
  showProfileLink = false,
}: ProviderReviewBannerProps) {
  const [isConfirmingDiscard, setIsConfirmingDiscard] = useState(false)
  const { pathname } = useLocation()
  const rateCardPath = getProfileSectionPath('rate-card')

  if (!profile) {
    return null
  }

  const editable = toEditableProfile(profile)
  const needsRateCard = !editable.rateCardAcceptedAtUtc
  const revision = profile.revision

  async function discard() {
    await onDiscard()
    setIsConfirmingDiscard(false)
  }

  return (
    <>
      {profile.rejectionReason ? (
        <div className="dashboard-alert dashboard-alert-danger" role="status">
          <div>
            <strong>
              {profile.verificationStatus === 'Verified'
                ? 'Your profile changes were rejected.'
                : 'Your profile was rejected.'}
            </strong>
            <p className="review-banner-detail">Reason: {profile.rejectionReason}</p>
          </div>
          {showProfileLink ? <Link to="/profile">Update profile</Link> : null}
        </div>
      ) : null}

      {revision ? (
        <div className="dashboard-alert dashboard-alert-warning" role="status">
          <div>
            <strong>{getRevisionTitle(profile)}</strong>
            <p className="review-banner-detail">
              {needsRateCard
                ? 'Accept the rate card to continue. Your approved profile stays live.'
                : 'Your approved profile stays live while these changes are reviewed.'}
            </p>
          </div>
          <div className="action-row">
            <button
              type="button"
              className="secondary-button"
              disabled={isSaving}
              onClick={() => setIsConfirmingDiscard(true)}
            >
              Discard changes
            </button>
            {needsRateCard ? (
              pathname === rateCardPath ? null : (
                <Link className="primary-link" to={rateCardPath}>
                  Open rate card
                </Link>
              )
            ) : hasDraftRevision(profile) ? (
              pathname === rateCardPath ? null : (
                <button type="button" disabled={isSaving} onClick={onSubmit}>
                  Submit changes
                </button>
              )
            ) : showProfileLink ? (
              <Link className="secondary-link" to="/profile">
                View changes
              </Link>
            ) : null}
          </div>
        </div>
      ) : null}

      {profile.verificationStatus === 'Draft' && profile.submittedAtUtc ? (
        <div className="dashboard-alert dashboard-alert-warning" role="status">
          <div>
            <strong>Your profile was withdrawn from review.</strong>
            <p className="review-banner-detail">
              {needsRateCard
                ? 'Accept the rate card, then submit your profile again.'
                : 'Submit your profile again so an admin can review your changes.'}
            </p>
          </div>
          <div className="action-row">
            {needsRateCard || profile.services.length === 0 ? (
              pathname === rateCardPath && profile.services.length > 0 ? null : (
                <Link
                  className="primary-link"
                  to={profile.services.length ? rateCardPath : getProfileSectionPath('services')}
                >
                  Continue
                </Link>
              )
            ) : pathname === rateCardPath ? null : (
              <button type="button" disabled={isSaving} onClick={onSubmit}>
                Submit for verification
              </button>
            )}
          </div>
        </div>
      ) : null}

      {isConfirmingDiscard ? (
        <ConfirmDialog
          title="Discard pending changes?"
          message="Your profile will go back to the approved details."
          confirmLabel="Discard"
          isBusy={isSaving}
          onConfirm={() => void discard()}
          onCancel={() => setIsConfirmingDiscard(false)}
        />
      ) : null}
    </>
  )
}

function getRevisionTitle(profile: ProviderProfile): string {
  if (hasPendingRevision(profile)) {
    return 'Your changes are waiting for admin review.'
  }

  if (hasDraftRevision(profile)) {
    return 'Your changes are saved but not submitted yet.'
  }

  return 'Your new services are not live yet.'
}
