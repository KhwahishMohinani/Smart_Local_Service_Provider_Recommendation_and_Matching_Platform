import { useEffect, useRef, useState, type MouseEvent } from 'react'
import type { UpdateProviderProfileRequest } from '../api/providerApi'
import { ConfirmDialog } from '../components/ConfirmDialog'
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
  const [profileNotice, setProfileNotice] = useState('')
  const [reverificationPrompt, setReverificationPrompt] = useState<string | null>(null)
  const reverificationResolveRef = useRef<((value: boolean) => void) | null>(null)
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
  const pastSubmission = isPastSubmission(profile)
  const canSubmitVerification =
    hasCompleteIdentityProof(profile) && hasServices && Boolean(profile?.rateCardAcceptedAtUtc) && !pastSubmission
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

  function askReverification(message: string): Promise<boolean> {
    return new Promise((resolve) => {
      reverificationResolveRef.current = resolve
      setReverificationPrompt(message)
    })
  }

  function closeReverification(confirmed: boolean) {
    setReverificationPrompt(null)
    reverificationResolveRef.current?.(confirmed)
    reverificationResolveRef.current = null
  }

  function noteIfSentForReview(previous: ProviderProfile | null, updated: ProviderProfile | null) {
    if (
      previous &&
      (previous.verificationStatus === 'Verified' || previous.verificationStatus === 'PendingVerification') &&
      updated?.verificationStatus === 'Draft'
    ) {
      setProfileNotice(
        'Your changes were saved and sent back for admin review. You are not verified until approval.',
      )
    }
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

    if (wouldProfileChangeRequireReverification(profile, form)) {
      const confirmed = await askReverification(
        'Changing your business name or address sends your profile back for admin review. You will not stay verified until it is approved again. Save anyway?',
      )
      if (!confirmed) {
        return null
      }
    }

    const previous = profile
    const updated = await details.saveProfile()
    noteIfSentForReview(previous, updated)
    return updated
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

    if (wouldIdentityChangeRequireReverification(profile, identity.hasChanges)) {
      const confirmed = await askReverification(
        'Changing identity proof sends your profile back for admin review. You will not stay verified until it is approved again. Save anyway?',
      )
      if (!confirmed) {
        return null
      }
    }

    const previous = profile
    const updated = await identity.save()
    noteIfSentForReview(previous, updated)
    return updated
  }

  type SectionSaveMode = 'advance' | 'switch'

  async function saveSection(mode: SectionSaveMode, switchTargetIndex?: number): Promise<boolean> {
    if (section === PERSONAL_DETAILS_SECTION.id) {
      return savePersonal()
    }

    if (section === 'business' || section === 'location') {
      if (mode === 'advance' && section === 'business' && !hasBusinessDetails) {
        showError('Add your business name and description before continuing.')
        return false
      }

      const shouldSaveProfile =
        details.hasChanges ||
        (mode === 'advance' && section === 'location' && !profile) ||
        (mode === 'switch' &&
          !profile &&
          switchTargetIndex !== undefined &&
          switchTargetIndex > PROFILE_TABS.findIndex((item) => item.id === 'location') &&
          hasBusinessDetails &&
          hasLocationDetails)

      if (!shouldSaveProfile) {
        return true
      }

      return Boolean(await saveProfile())
    }

    if (section === 'identity') {
      if (mode === 'advance' && !profile) {
        showError('Save your business details and location before adding identity proof.', 'location')
        return false
      }

      const needsIdentitySave =
        identity.hasChanges || (mode === 'advance' && !hasCompleteIdentityProof(profile))

      if (!needsIdentitySave) {
        return true
      }

      if (mode === 'switch' && !identity.hasChanges) {
        return true
      }

      if (mode === 'switch' && !hasIdentityDetails && !hasCompleteIdentityProof(profile)) {
        return true
      }

      return Boolean(await saveIdentity())
    }

    if (section === 'services' && mode === 'advance') {
      if (!profile) {
        showError('Save your business details and location before adding services.', 'location')
        return false
      }

      if (!hasCompleteIdentityProof(profile)) {
        showError('Add identity proof before adding services.', 'identity')
        return false
      }

      if (services.selectedServiceIds.length > 0) {
        showError('Add the selected services or clear your selection before continuing.')
        return false
      }

      if (!hasServices) {
        showError('Add at least one service before continuing.')
        return false
      }
    }

    return true
  }

  async function goToNextSection() {
    if (!nextTab || isSaving) {
      return
    }

    setPageError(null)
    if (!(await saveSection('advance'))) {
      return
    }

    goTo(nextTab.path)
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
      if (await saveSection('switch', targetIndex)) {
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

    if (!pastSubmission) {
      await details.submitVerification()
      return
    }

    if (!isPastSubmission(latestProfile)) {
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
                disabled={isSaving || (!pastSubmission && !canSubmitVerification)}
              >
                {isSaving ? 'Saving...' : pastSubmission ? 'Done' : 'Submit for verification'}
              </button>
            )}
          </div>
        </section>
      </div>

      {currentError ? <p className="form-error" role="alert">{currentError}</p> : null}
      {actions.error ? <p className="form-error" role="alert">{actions.error}</p> : null}
      {profileNotice ? <p className="status-message">{profileNotice}</p> : null}
      {!profileNotice && actions.statusMessage ? (
        <p className="status-message">{actions.statusMessage}</p>
      ) : null}

      {reverificationPrompt ? (
        <ConfirmDialog
          title="Send profile for review?"
          message={reverificationPrompt}
          confirmLabel="Save changes"
          cancelLabel="Keep editing"
          isBusy={isSaving}
          onConfirm={() => closeReverification(true)}
          onCancel={() => closeReverification(false)}
        />
      ) : null}
    </div>
  )
}

function isPastSubmission(profile: ProviderProfile | null): boolean {
  const status = profile?.verificationStatus
  return status === 'Verified' || status === 'PendingVerification' || status === 'Suspended'
}

function wouldProfileChangeRequireReverification(
  profile: ProviderProfile | null,
  form: UpdateProviderProfileRequest,
): boolean {
  if (!profile) {
    return false
  }

  const status = profile.verificationStatus
  if (status !== 'Verified' && status !== 'PendingVerification') {
    return false
  }

  return (
    form.businessName.trim() !== profile.businessName || form.address.trim() !== profile.address
  )
}

function wouldIdentityChangeRequireReverification(
  profile: ProviderProfile | null,
  identityHasChanges: boolean,
): boolean {
  if (!profile || !identityHasChanges) {
    return false
  }

  const status = profile.verificationStatus
  return status === 'Verified' || status === 'PendingVerification'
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
