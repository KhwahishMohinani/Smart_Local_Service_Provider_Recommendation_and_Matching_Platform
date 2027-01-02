import type { ProviderProfile } from '../api/providerApi'
import { parseUtcDate } from '../utils/formatUtcDate'

export const SERVICE_RADIUS_MAX_KM = 50
export const REJECTION_REASON_MAX_LENGTH = 500

/** The profile as the provider edits it, with any pending changes laid over the live values. */
export function toEditableProfile(profile: ProviderProfile): ProviderProfile {
  const { revision } = profile
  if (!revision) {
    return profile
  }

  const stagedCategories = new Map(revision.categories.map((category) => [category.categoryId, category]))
  const categories = [
    ...profile.categories.map((category) => stagedCategories.get(category.categoryId) ?? category),
    ...revision.categories.filter(
      (staged) => !profile.categories.some((category) => category.categoryId === staged.categoryId),
    ),
  ].sort((left, right) => left.categoryName.localeCompare(right.categoryName))

  return {
    ...profile,
    businessName: revision.businessName,
    address: revision.address,
    postalAddress: revision.postalAddress,
    latitude: revision.latitude,
    longitude: revision.longitude,
    rateCardAcceptedAtUtc: revision.rateCardAcceptedAtUtc,
    identityDocumentType: revision.identityDocumentType,
    identityDocumentNumber: revision.identityDocumentNumber,
    identityDocumentFileName: revision.identityDocumentFileName,
    categories,
  }
}

export function isSameText(left: string, right: string): boolean {
  return left.trim().toLowerCase() === right.trim().toLowerCase()
}

export function hasDraftRevision(profile: ProviderProfile | null): boolean {
  return Boolean(profile?.revision?.requiresReview && profile.revision.status === 'Draft')
}

export function hasPendingRevision(profile: ProviderProfile | null): boolean {
  return profile?.revision?.status === 'PendingVerification'
}

export function isApprovedCategory(profile: ProviderProfile, categoryId: number): boolean {
  return (
    profile.categories.some((category) => category.categoryId === categoryId) &&
    profile.services.some((service) => service.categoryId === categoryId)
  )
}

export function getReviewWarning(profile: ProviderProfile | null): string | null {
  if (!profile) {
    return null
  }

  if (profile.verificationStatus === 'PendingVerification') {
    return 'Saving this change withdraws your profile from review. You will need to submit it for verification again.'
  }

  if (profile.verificationStatus !== 'Verified') {
    return null
  }

  if (hasPendingRevision(profile)) {
    return 'Saving this change withdraws your pending changes from review. You will need to submit them again.'
  }

  if (hasDraftRevision(profile)) {
    return null
  }

  return 'This change needs admin approval. Your current profile stays live until an admin approves it.'
}

export function formatReviewDate(value: string): string {
  return parseUtcDate(value).toLocaleString('en-IN', {
    day: 'numeric',
    month: 'short',
    year: 'numeric',
    hour: 'numeric',
    minute: '2-digit',
  })
}
