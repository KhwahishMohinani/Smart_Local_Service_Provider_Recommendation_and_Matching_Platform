import { useEffect, useState } from 'react'
import { NavLink, Navigate, useNavigate, useOutletContext, useParams } from 'react-router-dom'
import { ProviderIdentityForm } from '../components/ProviderIdentityForm'
import { ProviderProfileForm } from '../components/ProviderProfileForm'
import { ProviderServicesPanel } from '../components/ProviderServicesPanel'
import type { ProviderProfileOutletContext } from '../layout/ProviderProfileLayout'
import {
  PROFILE_SECTIONS,
  getProfileSectionPath,
  getProviderSetupSteps,
  hasCompleteIdentityProof,
  isProfileSectionId,
} from '../providers/providerSetup'

export function ProviderProfilePage() {
  const workspace = useOutletContext<ProviderProfileOutletContext>()
  const { section } = useParams()
  const navigate = useNavigate()
  const [pageError, setPageError] = useState('')

  useEffect(() => {
    workspace.clearMessages()
  }, [section])

  if (section === 'verification') {
    return <Navigate to="/profile/rate-card" replace />
  }

  if (!isProfileSectionId(section)) {
    return <Navigate to="/profile/business" replace />
  }

  if (workspace.isLoading) {
    return (
      <section className="workspace-card">
        <p>Loading provider profile...</p>
      </section>
    )
  }

  const steps = getProviderSetupSteps(workspace.profile)
  const currentIndex = PROFILE_SECTIONS.findIndex((item) => item.id === section)
  const previousSection = currentIndex > 0 ? PROFILE_SECTIONS[currentIndex - 1] : null
  const nextSection = currentIndex < PROFILE_SECTIONS.length - 1 ? PROFILE_SECTIONS[currentIndex + 1] : null
  const canSaveProfile = section === 'business' || section === 'location'
  const canSaveIdentity = section === 'identity'
  const hasBusinessDetails =
    Boolean(workspace.form.businessName.trim()) && Boolean(workspace.form.description.trim())
  const hasIdentityDraft =
    Boolean(workspace.identityDocumentType) &&
    Boolean(workspace.identityDocumentNumber.trim()) &&
    Boolean(workspace.identityDocumentFile || workspace.profile?.identityDocumentFileName)
  const canSubmitVerification =
    Boolean(workspace.profile?.identityDocumentFileName) &&
    (workspace.profile?.services.length ?? 0) > 0 &&
    Boolean(workspace.profile?.rateCardAcceptedAtUtc) &&
    workspace.profile?.verificationStatus !== 'Verified' &&
    workspace.profile?.verificationStatus !== 'Suspended'

  async function saveCurrentProfile() {
    setPageError('')

    if (!hasBusinessDetails) {
      setPageError('Add your business name and description before saving.')
      if (section !== 'business') {
        navigate(getProfileSectionPath('business'))
      }
      return false
    }

    if (!workspace.form.address.trim() || workspace.form.serviceRadiusKm <= 0) {
      setPageError('Add your address and service radius on Location and availability before saving.')
      if (section !== 'location') {
        navigate(getProfileSectionPath('location'))
      }
      return false
    }

    return workspace.saveProfile()
  }

  async function saveCurrentIdentity() {
    setPageError('')

    if (!workspace.profile) {
      setPageError('Save your business details and location before adding identity proof.')
      navigate(getProfileSectionPath('location'))
      return false
    }

    if (!workspace.identityDocumentType || !workspace.identityDocumentNumber.trim()) {
      setPageError('Select a document type and enter the document number before saving.')
      return false
    }

    if (!workspace.identityDocumentFile && !workspace.profile.identityDocumentFileName) {
      setPageError('Upload a scan or photo of the identity document before saving.')
      return false
    }

    return workspace.saveIdentity()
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
      const saved = hasIdentityDraft ? await saveCurrentIdentity() : false
      if (!saved && !hasCompleteIdentityProof(workspace.profile)) {
        if (!hasIdentityDraft) {
          setPageError('Add identity proof before continuing.')
        }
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
        {workspace.profile?.verificationStatus && workspace.profile.verificationStatus !== 'Draft' ? (
          <p className="status-pill">{formatStatus(workspace.profile.verificationStatus)}</p>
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
              form={workspace.form}
              section={section}
              isSaving={workspace.isSaving}
              onChange={workspace.setForm}
              onSubmit={async () => {
                await saveCurrentProfile()
              }}
            />
          ) : section === 'identity' ? (
            workspace.profile ? (
              <ProviderIdentityForm
                documentType={workspace.identityDocumentType}
                documentNumber={workspace.identityDocumentNumber}
                selectedFileName={workspace.identityDocumentFile?.name ?? ''}
                savedFileName={workspace.profile.identityDocumentFileName}
                isSaving={workspace.isSaving}
                onDocumentTypeChange={workspace.setIdentityDocumentType}
                onDocumentNumberChange={workspace.setIdentityDocumentNumber}
                onFileChange={workspace.setIdentityDocumentFile}
                onViewSavedDocument={async () => {
                  await workspace.viewIdentityDocument()
                }}
                onSubmit={async () => {
                  await saveCurrentIdentity()
                }}
              />
            ) : (
              <p>Save your business details and location before adding identity proof.</p>
            )
          ) : (
            <ProviderServicesPanel
              profile={workspace.profile}
              section={section}
              categories={workspace.categories}
              catalogueServices={workspace.catalogueServices}
              selectedCategoryId={workspace.selectedCategoryId}
              selectedServiceIds={workspace.selectedServiceIds}
              experienceYears={workspace.experienceYears}
              isSaving={workspace.isSaving}
              onSelectedCategoryIdChange={workspace.changeSelectedCategory}
              onSelectedServiceIdsChange={workspace.setSelectedServiceIds}
              onExperienceYearsChange={workspace.setExperienceYears}
              onAddServices={async () => {
                await workspace.addServices()
              }}
              onRemoveService={async (offeredServiceId) => {
                await workspace.removeService(offeredServiceId)
              }}
              onAcceptRateCard={async () => {
                await workspace.acceptRateCard()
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
                disabled={workspace.isSaving}
              >
                {workspace.isSaving ? 'Saving...' : 'Save'}
              </button>
            ) : null}
            {canSaveIdentity ? (
              <button
                type="submit"
                form="provider-identity-form"
                className="secondary-button"
                disabled={workspace.isSaving || !workspace.profile}
              >
                {workspace.isSaving ? 'Saving...' : 'Save'}
              </button>
            ) : null}
            {nextSection ? (
              <button
                type="button"
                onClick={() => void goToNextSection()}
                disabled={
                  workspace.isSaving ||
                  (section === 'business' && !hasBusinessDetails) ||
                  (section === 'identity' && !hasIdentityDraft)
                }
              >
                Next
              </button>
            ) : null}
            {section === 'rate-card' ? (
              <button
                type="button"
                onClick={() => void workspace.submitVerification()}
                disabled={workspace.isSaving || !canSubmitVerification}
              >
                Submit for verification
              </button>
            ) : null}
          </div>
        </section>
      </div>

      {pageError ? <p className="form-error" role="alert">{pageError}</p> : null}
      {workspace.error ? <p className="form-error" role="alert">{workspace.error}</p> : null}
      {workspace.statusMessage ? <p className="status-message">{workspace.statusMessage}</p> : null}
    </div>
  )
}

function formatStatus(status: string | undefined): string {
  if (!status) {
    return 'No profile yet'
  }

  if (status === 'PendingVerification') {
    return 'Pending review'
  }

  return status
}
