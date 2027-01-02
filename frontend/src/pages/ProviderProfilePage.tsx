import { useEffect, useState, type MouseEvent } from 'react'
import { NavLink, Navigate, useNavigate, useOutletContext, useParams } from 'react-router-dom'
import type { ProviderProfile } from '../api/providerApi'
import { AccountProfileFields } from '../components/AccountProfileForm'
import { ConfirmDialog } from '../components/ConfirmDialog'
import { ProviderIdentityForm } from '../components/ProviderIdentityForm'
import { ProviderProfileForm } from '../components/ProviderProfileForm'
import { ProviderReviewBanner } from '../components/ProviderReviewBanner'
import { ProviderServicesPanel } from '../components/ProviderServicesPanel'
import type { ProviderProfileOutletContext } from '../layout/ProviderProfileLayout'
import { StatusPill } from '../components/StatusPill'
import { formatPostalAddress, isCompletePostalAddress } from '../address/postalAddress'
import { hasDraftRevision, isSameText, SERVICE_RADIUS_MAX_KM } from '../providers/providerReview'
import { toErrorMessage } from '../providers/useActionRunner'
import { validateFullName } from './useRegisterForm'
import {
  PERSONAL_DETAILS_SECTION,
  PROFILE_SECTIONS,
  getFirstIncompleteProfileSectionPath,
  getProviderSetupSteps,
  hasCompleteIdentityProof,
  isProfileNavSectionComplete,
  isProfileNavSectionUnlocked,
  isProfileSectionId,
} from '../providers/providerSetup'

const PROFILE_TABS = [PERSONAL_DETAILS_SECTION, ...PROFILE_SECTIONS]

export function ProviderProfilePage() {
  const { actions, review, personal, details, identity, services, isLoading } =
    useOutletContext<ProviderProfileOutletContext>()
  const { profile: liveProfile, editableProfile: profile, form } = details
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
  const hasLocationDetails = isCompletePostalAddress(form.address) && form.serviceRadiusKm >= 1
  const hasIdentityDetails =
    Boolean(identity.documentType) &&
    Boolean(identity.documentNumber.trim()) &&
    identity.hasFile
  const hasServices = (profile?.services.length ?? 0) > 0
  const personalComplete = Boolean(personal.profile?.fullName.trim() && personal.profile.email)
  const navProgress = { hasBusinessDetails, hasLocationDetails, hasIdentityDetails }
  const canFinish = canFinishProfile(profile)
  const canSubmitVerification =
    hasCompleteIdentityProof(profile) && hasServices && Boolean(profile?.rateCardAcceptedAtUtc) && !canFinish
  const currentError =
    pageError?.section === section && pageError.servicesKey === servicesKey ? pageError.message : ''
  const formId = getSectionFormId(section, Boolean(personal.profile), Boolean(profile))

  if (
    section &&
    !isProfileNavSectionUnlocked(section, profile, steps, navProgress, personalComplete)
  ) {
    return (
      <Navigate
        to={getFirstIncompleteProfileSectionPath(profile, steps, navProgress, personalComplete)}
        replace
      />
    )
  }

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

  async function savePersonal(onReloaded?: (latest: ProviderProfile) => void): Promise<boolean> {
    if (!personal.hasChanges) {
      return true
    }

    const liveName = personal.profile?.fullName ?? ''
    const shownName = liveProfile?.revision?.fullName ?? liveName
    const needsReview =
      !validateFullName(personal.fullName) &&
      !isSameText(liveName, personal.fullName) &&
      !isSameText(shownName, personal.fullName)
    if (needsReview && !(await review.confirmReview(liveProfile))) {
      return false
    }

    const saved = await personal.save()
    if (!saved && section !== PERSONAL_DETAILS_SECTION.id) {
      goTo(PERSONAL_DETAILS_SECTION.path)
    }
    if (saved && liveProfile) {
      try {
        const latest = await details.reloadProfile()
        onReloaded?.(latest)
      } catch (reloadError) {
        actions.setError(toErrorMessage(reloadError, 'Unable to load provider profile.'))
      }
    }
    return saved
  }

  async function saveProfile(): Promise<ProviderProfile | null> {
    if (!hasBusinessDetails) {
      showError('Add your business name and description before continuing.', 'business')
      return null
    }

    if (!hasLocationDetails) {
      showError(
        'Add country, state, city, PIN code, area, building, and a service radius of at least 1 km before continuing.',
        'location',
      )
      return null
    }

    if (form.serviceRadiusKm > SERVICE_RADIUS_MAX_KM) {
      showError(`Service radius must be ${SERVICE_RADIUS_MAX_KM} km or less.`, 'location')
      return null
    }

    if (
      liveProfile &&
      profile &&
      needsDetailsReview(liveProfile, profile, form.businessName, formatPostalAddress(form.address))
    ) {
      if (!(await review.confirmReview(liveProfile))) {
        return null
      }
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

    if (!identity.hasFile) {
      showError('Upload a scan or photo of the identity document before continuing.', 'identity')
      return null
    }

    if (!identity.file && identity.needsNewFile) {
      showError('Upload a new scan or photo when you change the document type.', 'identity')
      return null
    }

    if (identity.hasChanges && !(await review.confirmReview(liveProfile))) {
      return null
    }

    return identity.save()
  }

  async function submitFromBanner() {
    if (isSaving) {
      return
    }

    setPageError(null)
    if (!(await savePersonal())) {
      return
    }
    if (details.hasChanges && !(await saveProfile())) {
      return
    }
    if (identity.hasChanges && !(await saveIdentity())) {
      return
    }

    await details.submitVerification()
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

    const targetSection = PROFILE_TABS[targetIndex]
    if (
      !isProfileNavSectionUnlocked(targetSection.id, profile, steps, navProgress, personalComplete)
    ) {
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
    let latestProfile = liveProfile
    if (!(await savePersonal((latest) => (latestProfile = latest)))) {
      return
    }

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

    const acceptedAt = latestProfile?.revision
      ? latestProfile.revision.rateCardAcceptedAtUtc
      : latestProfile?.rateCardAcceptedAtUtc
    if (latestProfile?.verificationStatus !== 'Suspended' && !acceptedAt) {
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
        {profile?.verificationStatus && (profile.verificationStatus !== 'Draft' || profile.submittedAtUtc) ? (
          <StatusPill status={profile.verificationStatus} />
        ) : null}
      </section>

      <ProviderReviewBanner
        profile={liveProfile}
        isSaving={isSaving}
        onSubmit={() => void submitFromBanner()}
        onDiscard={details.discardRevision}
      />

      <div className="profile-editor">
        <nav className="profile-section-nav" aria-label="Partner profile sections">
          {PROFILE_TABS.map((item, index) => {
            const isComplete = isProfileNavSectionComplete(
              item.id,
              profile,
              steps,
              navProgress,
              personalComplete,
            )
            const isUnlocked = isProfileNavSectionUnlocked(
              item.id,
              profile,
              steps,
              navProgress,
              personalComplete,
            )
            const status = (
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
            )

            if (!isUnlocked) {
              return (
                <span
                  key={item.id}
                  className="profile-section-link profile-section-link-disabled"
                  aria-disabled="true"
                >
                  <span>{item.label}</span>
                  {status}
                </span>
              )
            }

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
                {status}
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
              previousAddress={profile?.address}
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
                isSaving={isSaving}
                onSubmit={goToNextSection}
              />
            ) : (
              <p>Save your business details and location before adding identity proof.</p>
            )
          ) : (
            <ProviderServicesPanel
              profile={liveProfile}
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
                {isSaving
                  ? 'Saving...'
                  : canFinish
                    ? 'Done'
                    : hasDraftRevision(profile)
                      ? 'Submit changes'
                      : 'Submit for verification'}
              </button>
            )}
          </div>
        </section>
      </div>

      {currentError ? <p className="form-error" role="alert">{currentError}</p> : null}
      {actions.error ? <p className="form-error" role="alert">{actions.error}</p> : null}
      {review.warning ? (
        <ConfirmDialog
          title="Save this change for review?"
          message={review.warning}
          confirmLabel="Save change"
          onConfirm={review.confirm}
          onCancel={review.cancel}
        />
      ) : null}
    </div>
  )
}

function canFinishProfile(profile: ProviderProfile | null): boolean {
  const status = profile?.verificationStatus
  if (hasDraftRevision(profile)) {
    return false
  }
  return status === 'Verified' || status === 'PendingVerification' || status === 'Suspended'
}

function needsDetailsReview(
  live: ProviderProfile,
  shown: ProviderProfile,
  businessName: string,
  address: string,
): boolean {
  const changes = (current: string, displayed: string, next: string) =>
    !isSameText(current, next) && !isSameText(displayed, next)
  return (
    changes(live.businessName, shown.businessName, businessName) ||
    changes(live.address, shown.address, address)
  )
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
