import { useEffect, useState, type MouseEvent } from 'react'
import { NavLink, Navigate, useNavigate, useOutletContext, useParams } from 'react-router-dom'
import type { ProviderProfile } from '../api/providerApi'
import { AccountProfileFields } from '../components/AccountProfileForm'
import { ProviderIdentityForm } from '../components/ProviderIdentityForm'
import { ProviderProfileForm } from '../components/ProviderProfileForm'
import { ProviderServicesPanel } from '../components/ProviderServicesPanel'
import type { ProviderProfileOutletContext } from '../layout/ProviderProfileLayout'
import { StatusPill } from '../components/StatusPill'
import {
  PERSONAL_DETAILS_SECTION,
  PROFILE_SECTIONS,
  getProviderSetupSteps,
  hasCompleteIdentityProof,
  isProfileSectionId,
} from '../providers/providerSetup'

const PROFILE_TABS = [PERSONAL_DETAILS_SECTION, ...PROFILE_SECTIONS]

export function ProviderProfilePage() {
  const { actions, personal, details, identity, services, isLoading } =
    useOutletContext<ProviderProfileOutletContext>()
  const { profile, form } = details
  const { section } = useParams()
  const navigate = useNavigate()
  const [pageError, setPageError] = useState<{ section: string; message: string; servicesKey: string } | null>(
    null,
  )
  const servicesKey = `${services.selectedServiceIds.join(',')}|${profile?.services.length ?? 0}`
  const hasUnsavedChanges = personal.hasChanges || details.hasChanges || identity.hasChanges

  useEffect(() => {
    actions.clearMessages()
  }, [section])

  useEffect(() => {
    if (!hasUnsavedChanges) {
      return
    }

    function warnBeforeUnload(event: BeforeUnloadEvent) {
      event.preventDefault()
    }

    window.addEventListener('beforeunload', warnBeforeUnload)
    return () => window.removeEventListener('beforeunload', warnBeforeUnload)
  }, [hasUnsavedChanges])

  if (section === 'verification') {
    return <Navigate to="/profile/rate-card" replace />
  }

  if (section !== PERSONAL_DETAILS_SECTION.id && !isProfileSectionId(section)) {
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
  const currentIndex = PROFILE_TABS.findIndex((item) => item.id === section)
  const nextTab = currentIndex < PROFILE_TABS.length - 1 ? PROFILE_TABS[currentIndex + 1] : null
  const isSaving = actions.isSaving || personal.isSaving
  const hasBusinessDetails = Boolean(form.businessName.trim()) && Boolean(form.description.trim())
  const hasLocationDetails = Boolean(form.address.trim()) && form.serviceRadiusKm >= 1
  const hasIdentityDetails =
    Boolean(identity.documentType) &&
    Boolean(identity.documentNumber.trim()) &&
    Boolean(identity.file || profile?.identityDocumentFileName)
  const hasServices = (profile?.services.length ?? 0) > 0
  const canFinish = canFinishProfile(profile)
  const canSubmitVerification =
    hasCompleteIdentityProof(profile) && hasServices && Boolean(profile?.rateCardAcceptedAtUtc) && !canFinish
  const currentError =
    pageError?.section === section && pageError.servicesKey === servicesKey ? pageError.message : ''
  const formId = getSectionFormId(section, Boolean(personal.profile), Boolean(profile))

  function showError(message: string, targetSection: string = section ?? '') {
    setPageError({ section: targetSection, message, servicesKey })
    if (targetSection !== section) {
      navigate(`/profile/${targetSection}`)
    }
  }

  function goTo(path: string) {
    setPageError(null)
    navigate(path)
  }

  async function savePersonal(): Promise<boolean> {
    if (!personal.hasChanges) {
      return true
    }

    const saved = await personal.save()
    if (!saved && section !== PERSONAL_DETAILS_SECTION.id) {
      goTo(PERSONAL_DETAILS_SECTION.path)
    }
    return saved
  }

  async function saveProfile(): Promise<ProviderProfile | null> {
    if (!hasBusinessDetails) {
      showError('Add your business name and description before continuing.', 'business')
      return null
    }

    if (!hasLocationDetails) {
      showError('Add your address and a service radius of at least 1 km before continuing.', 'location')
      return null
    }

    return details.saveProfile()
  }

  async function saveIdentity(): Promise<ProviderProfile | null> {
    if (!profile) {
      showError('Save your business details and location before adding identity proof.', 'location')
      return null
    }

    if (!identity.documentType || !identity.documentNumber.trim()) {
      showError('Select a document type and enter the document number before continuing.', 'identity')
      return null
    }

    if (!identity.file && !profile.identityDocumentFileName) {
      showError('Upload a scan or photo of the identity document before continuing.', 'identity')
      return null
    }

    return identity.save()
  }

  async function goToNextSection() {
    if (!nextTab || isSaving) {
      return
    }

    setPageError(null)

    if (section === PERSONAL_DETAILS_SECTION.id && !(await savePersonal())) {
      return
    }

    if (section === 'business') {
      if (!hasBusinessDetails) {
        showError('Add your business name and description before continuing.')
        return
      }

      if (profile && details.hasChanges && !(await saveProfile())) {
        return
      }
    }

    if (section === 'location' && (!profile || details.hasChanges) && !(await saveProfile())) {
      return
    }

    if (section === 'identity') {
      if (!profile) {
        showError('Save your business details and location before adding identity proof.', 'location')
        return
      }

      if (identity.hasChanges || !hasCompleteIdentityProof(profile)) {
        if (!(await saveIdentity())) {
          return
        }
      }
    }

    if (section === 'services') {
      if (!profile) {
        showError('Save your business details and location before adding services.', 'location')
        return
      }

      if (!hasCompleteIdentityProof(profile)) {
        showError('Add identity proof before adding services.', 'identity')
        return
      }

      if (services.selectedServiceIds.length > 0) {
        showError('Add the selected services or clear your selection before continuing.')
        return
      }

      if (!hasServices) {
        showError('Add at least one service before continuing.')
        return
      }
    }

    goTo(nextTab.path)
  }

  async function saveBeforeSwitching(targetIndex: number): Promise<boolean> {
    if (section === PERSONAL_DETAILS_SECTION.id) {
      return savePersonal()
    }

    if (section === 'business' || section === 'location') {
      if (!details.hasChanges) {
        return true
      }

      if (profile) {
        return Boolean(await saveProfile())
      }

      const locationIndex = PROFILE_TABS.findIndex((item) => item.id === 'location')
      if (targetIndex > locationIndex && hasBusinessDetails && hasLocationDetails) {
        return Boolean(await saveProfile())
      }

      return true
    }

    if (section === 'identity' && identity.hasChanges) {
      if (!hasIdentityDetails && !hasCompleteIdentityProof(profile)) {
        return true
      }

      return Boolean(await saveIdentity())
    }

    return true
  }

  function handleTabClick(event: MouseEvent<HTMLAnchorElement>, targetIndex: number) {
    if (event.button !== 0 || event.metaKey || event.ctrlKey || event.shiftKey || event.altKey) {
      return
    }

    event.preventDefault()
    if (isSaving || targetIndex === currentIndex) {
      return
    }

    void (async () => {
      setPageError(null)
      if (await saveBeforeSwitching(targetIndex)) {
        goTo(PROFILE_TABS[targetIndex].path)
      }
    })()
  }

  async function finishProfile() {
    if (isSaving) {
      return
    }

    setPageError(null)
    if (!(await savePersonal())) {
      return
    }

    let latestProfile = profile
    if (details.hasChanges) {
      latestProfile = await saveProfile()
      if (!latestProfile) {
        return
      }
    }

    if (identity.hasChanges) {
      latestProfile = await saveIdentity()
      if (!latestProfile) {
        return
      }
    }

    if (!canFinish) {
      await details.submitVerification()
      return
    }

    if (!canFinishProfile(latestProfile)) {
      showError('Your changes need admin review. Submit your profile for verification again.')
      return
    }

    if (latestProfile?.verificationStatus !== 'Suspended' && !latestProfile?.rateCardAcceptedAtUtc) {
      showError('Accept the rate card before finishing.')
      return
    }

    navigate('/dashboard')
  }

  return (
    <div className="workspace-page">
      <section className="workspace-hero">
        <div>
          <h1>Partner profile</h1>
          <p>Complete business details, location, identity proof, services, and the rate card before admin verification.</p>
        </div>
        {profile?.verificationStatus && profile.verificationStatus !== 'Draft' ? (
          <StatusPill status={profile.verificationStatus} />
        ) : null}
      </section>

      <div className="profile-editor">
        <nav className="profile-section-nav" aria-label="Partner profile sections">
          {PROFILE_TABS.map((item, index) => {
            const isComplete =
              item.id === PERSONAL_DETAILS_SECTION.id
                ? Boolean(personal.profile?.fullName.trim() && personal.profile.email)
                : Boolean(steps.find((setupStep) => setupStep.id === item.id)?.isComplete)

            return (
              <NavLink
                key={item.id}
                to={item.path}
                onClick={(event) => handleTabClick(event, index)}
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
          {section === PERSONAL_DETAILS_SECTION.id ? (
            <AccountProfileFields
              id="provider-personal-form"
              account={personal}
              showHeading
              onSubmit={goToNextSection}
            />
          ) : section === 'business' || section === 'location' ? (
            <ProviderProfileForm
              form={form}
              section={section}
              onChange={(nextForm) => {
                setPageError(null)
                details.setForm(nextForm)
              }}
              onSubmit={goToNextSection}
            />
          ) : section === 'identity' ? (
            profile ? (
              <ProviderIdentityForm
                identity={identity}
                savedFileName={profile.identityDocumentFileName}
                isSaving={isSaving}
                onSubmit={goToNextSection}
              />
            ) : (
              <p>Save your business details and location before adding identity proof.</p>
            )
          ) : (
            <ProviderServicesPanel
              profile={profile}
              section={section}
              selection={services}
              isSaving={isSaving}
              onAcceptRateCard={async () => {
                setPageError(null)
                await details.acceptRateCard()
              }}
            />
          )}

          <div className="profile-editor-actions">
            {nextTab ? (
              <button
                type={formId ? 'submit' : 'button'}
                form={formId}
                onClick={formId ? undefined : () => void goToNextSection()}
                disabled={isSaving || (section === PERSONAL_DETAILS_SECTION.id && personal.isLoading)}
              >
                {isSaving ? 'Saving...' : 'Next'}
              </button>
            ) : (
              <button
                type="button"
                onClick={() => void finishProfile()}
                disabled={isSaving || (!canFinish && !canSubmitVerification)}
              >
                {isSaving ? 'Saving...' : canFinish ? 'Done' : 'Submit for verification'}
              </button>
            )}
          </div>
        </section>
      </div>

      {currentError ? <p className="form-error" role="alert">{currentError}</p> : null}
      {actions.error ? <p className="form-error" role="alert">{actions.error}</p> : null}
      {actions.statusMessage ? <p className="status-message">{actions.statusMessage}</p> : null}
    </div>
  )
}

function canFinishProfile(profile: ProviderProfile | null): boolean {
  const status = profile?.verificationStatus
  return status === 'Verified' || status === 'PendingVerification' || status === 'Suspended'
}

function getSectionFormId(section: string, hasPersonal: boolean, hasProfile: boolean): string | undefined {
  if (section === PERSONAL_DETAILS_SECTION.id) {
    return hasPersonal ? 'provider-personal-form' : undefined
  }

  if (section === 'business' || section === 'location') {
    return 'provider-profile-form'
  }

  if (section === 'identity' && hasProfile) {
    return 'provider-identity-form'
  }

  return undefined
}
