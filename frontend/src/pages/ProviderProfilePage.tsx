import { useEffect, useState } from 'react'
import { NavLink, Navigate, useNavigate, useOutletContext, useParams } from 'react-router-dom'
import { ProviderIdentityForm } from '../components/ProviderIdentityForm'
import { ProviderProfileForm } from '../components/ProviderProfileForm'
import { ProviderServicesPanel } from '../components/ProviderServicesPanel'
import type { ProviderProfileOutletContext } from '../layout/ProviderProfileLayout'
import { formatStatus } from '../providers/formatStatus'
import {
  PROFILE_SECTIONS,
  getProfileSectionPath,
  getProviderSetupSteps,
  hasCompleteIdentityProof,
  isProfileSectionId,
} from '../providers/providerSetup'

export function ProviderProfilePage() {
  const { actions, details, identity, services, isLoading } = useOutletContext<ProviderProfileOutletContext>()
  const { profile, form } = details
  const { section } = useParams()
  const navigate = useNavigate()
  const [pageError, setPageError] = useState('')

  useEffect(() => {
    actions.clearMessages()
  }, [section])

  if (section === 'verification') {
    return <Navigate to="/profile/rate-card" replace />
  }

  if (!isProfileSectionId(section)) {
    return <Navigate to="/profile/business" replace />
  }

  if (isLoading) {
    return (
      <section className="workspace-card">
        <p>Loading provider profile...</p>
      </section>
    )
  }

  const steps = getProviderSetupSteps(profile)
  const currentIndex = PROFILE_SECTIONS.findIndex((item) => item.id === section)
  const previousSection = currentIndex > 0 ? PROFILE_SECTIONS[currentIndex - 1] : null
  const nextSection = currentIndex < PROFILE_SECTIONS.length - 1 ? PROFILE_SECTIONS[currentIndex + 1] : null
  const canSaveProfile = section === 'business' || section === 'location'
  const canSaveIdentity = section === 'identity'
  const hasBusinessDetails = Boolean(form.businessName.trim()) && Boolean(form.description.trim())
  const canSubmitVerification =
    hasCompleteIdentityProof(profile) &&
    (profile?.services.length ?? 0) > 0 &&
    Boolean(profile?.rateCardAcceptedAtUtc) &&
    profile?.verificationStatus !== 'Verified' &&
    profile?.verificationStatus !== 'Suspended'

  async function saveCurrentProfile() {
    setPageError('')

    if (!hasBusinessDetails) {
      setPageError('Add your business name and description before saving.')
      if (section !== 'business') {
        navigate(getProfileSectionPath('business'))
      }
      return false
    }

    if (!form.address.trim() || form.serviceRadiusKm <= 0) {
      setPageError('Add your address and service radius on Location and availability before saving.')
      if (section !== 'location') {
        navigate(getProfileSectionPath('location'))
      }
      return false
    }

    return details.saveProfile()
  }

  async function saveCurrentIdentity() {
    setPageError('')

    if (!profile) {
      setPageError('Save your business details and location before adding identity proof.')
      navigate(getProfileSectionPath('location'))
      return false
    }

    if (!identity.documentType || !identity.documentNumber.trim()) {
      setPageError('Select a document type and enter the document number before saving.')
      return false
    }

    if (!identity.file && !profile.identityDocumentFileName) {
      setPageError('Upload a scan or photo of the identity document before saving.')
      return false
    }

    return identity.save()
  }

  async function goToNextSection() {
    if (!nextSection) {
      return
    }

    if (section === 'business' && !hasBusinessDetails) {
      setPageError('Add your business name and description before continuing.')
      return
    }

    if (section === 'location') {
      const saved = await saveCurrentProfile()
      if (!saved) {
        return
      }
    }

    if (section === 'identity') {
      if (identity.hasDraft) {
        const saved = await saveCurrentIdentity()
        if (!saved) {
          return
        }
      } else if (!hasCompleteIdentityProof(profile)) {
        setPageError('Add identity proof before continuing.')
        return
      }
    }

    navigate(nextSection.path)
  }

  return (
    <div className="workspace-page">
      <section className="workspace-hero">
        <div>
          <p className="eyebrow">My Profile</p>
          <h1>Partner profile</h1>
          <p>Complete business details, location, identity proof, services, and the rate card before admin verification.</p>
        </div>
        {profile?.verificationStatus && profile.verificationStatus !== 'Draft' ? (
          <p className="status-pill">{formatStatus(profile.verificationStatus)}</p>
        ) : null}
      </section>

      <div className="profile-editor">
        <nav className="profile-section-nav" aria-label="Partner profile sections">
          {PROFILE_SECTIONS.map((item) => {
            const step = steps.find((setupStep) => setupStep.id === item.id)
            const isComplete = Boolean(step?.isComplete)

            return (
              <NavLink
                key={item.id}
                to={item.path}
                className={({ isActive }) =>
                  isActive ? 'profile-section-link profile-section-link-active' : 'profile-section-link'
                }
              >
                <span>{item.label}</span>
                <span
                  className={
                    isComplete
                      ? 'profile-section-status profile-section-status-complete'
                      : 'profile-section-status'
                  }
                  aria-label={isComplete ? 'Complete' : 'Incomplete'}
                >
                  {isComplete ? '✓' : ''}
                </span>
              </NavLink>
            )
          })}
        </nav>

        <section className="workspace-card profile-editor-card">
          {section === 'business' || section === 'location' ? (
            <ProviderProfileForm
              form={form}
              section={section}
              isSaving={actions.isSaving}
              onChange={details.setForm}
              onSubmit={async () => {
                await saveCurrentProfile()
              }}
            />
          ) : section === 'identity' ? (
            profile ? (
              <ProviderIdentityForm
                identity={identity}
                savedFileName={profile.identityDocumentFileName}
                isSaving={actions.isSaving}
                onSubmit={async () => {
                  await saveCurrentIdentity()
                }}
              />
            ) : (
              <p>Save your business details and location before adding identity proof.</p>
            )
          ) : (
            <ProviderServicesPanel
              profile={profile}
              section={section}
              selection={services}
              isSaving={actions.isSaving}
              onAcceptRateCard={async () => {
                await details.acceptRateCard()
              }}
            />
          )}

          <div className="profile-editor-actions">
            <button type="button" className="secondary-button" onClick={() => navigate('/dashboard')}>
              Cancel
            </button>
            {previousSection ? (
              <button
                type="button"
                className="secondary-button"
                onClick={() => navigate(previousSection.path)}
              >
                Back
              </button>
            ) : null}
            {canSaveProfile ? (
              <button
                type="submit"
                form="provider-profile-form"
                className="secondary-button"
                disabled={actions.isSaving}
              >
                {actions.isSaving ? 'Saving...' : 'Save'}
              </button>
            ) : null}
            {canSaveIdentity ? (
              <button
                type="submit"
                form="provider-identity-form"
                className="secondary-button"
                disabled={actions.isSaving || !profile}
              >
                {actions.isSaving ? 'Saving...' : 'Save'}
              </button>
            ) : null}
            {nextSection ? (
              <button
                type="button"
                onClick={() => void goToNextSection()}
                disabled={
                  actions.isSaving ||
                  (section === 'business' && !hasBusinessDetails) ||
                  (section === 'identity' && !identity.hasDraft)
                }
              >
                Next
              </button>
            ) : null}
            {section === 'rate-card' ? (
              <button
                type="button"
                onClick={() => void details.submitVerification()}
                disabled={actions.isSaving || !canSubmitVerification}
              >
                Submit for verification
              </button>
            ) : null}
          </div>
        </section>
      </div>

      {pageError ? <p className="form-error" role="alert">{pageError}</p> : null}
      {actions.error ? <p className="form-error" role="alert">{actions.error}</p> : null}
      {actions.statusMessage ? <p className="status-message">{actions.statusMessage}</p> : null}
    </div>
  )
}
