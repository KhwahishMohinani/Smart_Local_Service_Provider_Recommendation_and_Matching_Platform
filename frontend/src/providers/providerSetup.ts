import type { ProviderProfile } from '../api/providerApi'
import { formatStatus } from './formatStatus'

export const PROFILE_SECTIONS = [
  { id: 'business', label: 'Business details', path: '/profile/business' },
  { id: 'location', label: 'Location and availability', path: '/profile/location' },
  { id: 'identity', label: 'Identity proof', path: '/profile/identity' },
  { id: 'services', label: 'Services', path: '/profile/services' },
  { id: 'rate-card', label: 'Rate card', path: '/profile/rate-card' },
] as const

export type ProfileSectionId = (typeof PROFILE_SECTIONS)[number]['id']

// Kept outside PROFILE_SECTIONS because personal details are not part of provider onboarding.
export const PERSONAL_DETAILS_SECTION = {
  id: 'personal',
  label: 'Personal details',
  path: '/profile/personal',
} as const

export const IDENTITY_DOCUMENT_TYPES = [
  { value: 'Aadhaar', label: 'Aadhaar card' },
  { value: 'Passport', label: 'Passport' },
  { value: 'DrivingLicence', label: 'Driving licence' },
] as const

export interface ProviderSetupStep {
  id: string
  title: string
  description: string
  href: string
  isComplete: boolean
  statusLabel: string
}

export function isProfileSectionId(value: string | undefined): value is ProfileSectionId {
  return PROFILE_SECTIONS.some((section) => section.id === value)
}

export function getProfileSectionPath(sectionId: ProfileSectionId): string {
  return `/profile/${sectionId}`
}

export function isProviderProfilePath(pathname: string): boolean {
  return pathname === '/profile' || pathname.startsWith('/profile/')
}

export function hasCompleteIdentityProof(profile: ProviderProfile | null): boolean {
  return Boolean(
    profile?.identityDocumentType &&
      profile.identityDocumentNumber?.trim() &&
      profile.identityDocumentFileName,
  )
}

export interface ProfileNavProgress {
  hasBusinessDetails: boolean
  hasLocationDetails: boolean
  hasIdentityDetails: boolean
}

const PROFILE_NAV_ORDER = [
  PERSONAL_DETAILS_SECTION.id,
  ...PROFILE_SECTIONS.map((section) => section.id),
] as const

export function isProfileNavSectionComplete(
  sectionId: string,
  profile: ProviderProfile | null,
  setupSteps: ProviderSetupStep[],
  progress: ProfileNavProgress,
  personalComplete: boolean,
): boolean {
  if (sectionId === PERSONAL_DETAILS_SECTION.id) {
    return personalComplete
  }

  const savedStep = setupSteps.find((step) => step.id === sectionId)
  switch (sectionId) {
    case 'business':
      return Boolean(savedStep?.isComplete || progress.hasBusinessDetails)
    case 'location':
      return Boolean(savedStep?.isComplete || progress.hasLocationDetails)
    case 'identity':
      return hasCompleteIdentityProof(profile) || progress.hasIdentityDetails
    default:
      return Boolean(savedStep?.isComplete)
  }
}

export function isProfileNavSectionUnlocked(
  sectionId: string,
  profile: ProviderProfile | null,
  setupSteps: ProviderSetupStep[],
  progress: ProfileNavProgress,
  personalComplete: boolean,
): boolean {
  const targetIndex = PROFILE_NAV_ORDER.indexOf(sectionId as (typeof PROFILE_NAV_ORDER)[number])
  if (targetIndex <= 0) {
    return true
  }

  return PROFILE_NAV_ORDER.slice(0, targetIndex).every((previousId) =>
    isProfileNavSectionComplete(previousId, profile, setupSteps, progress, personalComplete),
  )
}

export function getFirstIncompleteProfileSectionPath(
  profile: ProviderProfile | null,
  setupSteps: ProviderSetupStep[],
  progress: ProfileNavProgress,
  personalComplete: boolean,
): string {
  const firstIncomplete = PROFILE_NAV_ORDER.find(
    (sectionId) =>
      !isProfileNavSectionComplete(sectionId, profile, setupSteps, progress, personalComplete),
  )

  return `/profile/${firstIncomplete ?? PROFILE_NAV_ORDER[PROFILE_NAV_ORDER.length - 1]}`
}

export function getProviderSetupSteps(profile: ProviderProfile | null): ProviderSetupStep[] {
  const hasProfile = profile !== null
  const hasIdentity = hasCompleteIdentityProof(profile)
  const hasServices = (profile?.services.length ?? 0) > 0
  const hasLocation = Boolean(profile?.postalAddress?.state.trim() && profile.postalAddress.city.trim() && profile.postalAddress.building.trim())
  const hasAcceptedRateCard = Boolean(profile?.rateCardAcceptedAtUtc)
  const verificationStatus = profile?.verificationStatus ?? 'No profile yet'
  const isSubmittedForReview =
    verificationStatus === 'PendingVerification' || verificationStatus === 'Verified'

  return [
    {
      id: 'business',
      title: 'Business information',
      description: 'Add your listing name and a short description customers will see.',
      href: getProfileSectionPath('business'),
      isComplete: hasProfile,
      statusLabel: hasProfile ? 'Complete' : 'Not started',
    },
    {
      id: 'location',
      title: 'Service location',
      description: 'Set your address and service radius.',
      href: getProfileSectionPath('location'),
      isComplete: hasLocation,
      statusLabel: hasLocation ? 'Complete' : 'Not started',
    },
    {
      id: 'identity',
      title: 'Identity proof',
      description: 'Upload Aadhaar, passport, or driving licence for admin review.',
      href: getProfileSectionPath('identity'),
      isComplete: hasIdentity,
      statusLabel: hasIdentity ? 'Complete' : 'Not started',
    },
    {
      id: 'services',
      title: 'Register your services',
      description: 'Choose catalogue services and your experience in each category.',
      href: getProfileSectionPath('services'),
      isComplete: hasServices,
      statusLabel: hasServices ? 'Complete' : 'Not started',
    },
    {
      id: 'rate-card',
      title: 'Accept the rate card',
      description: 'Review customer price, commission, and your take-home for each service.',
      href: getProfileSectionPath('rate-card'),
      isComplete: hasAcceptedRateCard,
      statusLabel: hasAcceptedRateCard ? 'Complete' : 'Not started',
    },
    {
      id: 'verification',
      title: 'Submit for verification',
      description: 'Accept the rate card, then send your profile for admin review.',
      href: getProfileSectionPath('rate-card'),
      isComplete: isSubmittedForReview,
      statusLabel: formatVerificationStepLabel(
        verificationStatus,
        hasProfile,
        hasIdentity,
        hasServices,
        hasAcceptedRateCard,
      ),
    },
  ]
}

export function getCompletedSetupCount(steps: ProviderSetupStep[]): number {
  return steps.filter((step) => step.isComplete).length
}

export function getNextSetupPath(steps: ProviderSetupStep[]): string {
  return steps.find((step) => !step.isComplete)?.href ?? '/profile'
}

function formatVerificationStepLabel(
  verificationStatus: string,
  hasProfile: boolean,
  hasIdentity: boolean,
  hasServices: boolean,
  hasAcceptedRateCard: boolean,
): string {
  if (verificationStatus === 'Verified') {
    return 'Verified'
  }

  if (
    verificationStatus === 'PendingVerification' ||
    verificationStatus === 'Rejected' ||
    verificationStatus === 'Suspended'
  ) {
    return formatStatus(verificationStatus)
  }

  if (hasProfile && hasIdentity && hasServices && hasAcceptedRateCard) {
    return 'Ready to submit'
  }

  return 'Not started'
}
