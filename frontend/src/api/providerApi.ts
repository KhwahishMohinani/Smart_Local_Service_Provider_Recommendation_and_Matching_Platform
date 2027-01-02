import type { PostalAddress } from '../address/postalAddress'
import type { AccountProfile } from './accountApi'
import { downloadFile, sendFormData, sendJson } from './http'

export interface ProviderCategoryExperience {
  categoryId: number
  categoryName: string
  experienceYears: number
}

export interface ProviderOfferedService {
  id: number
  serviceId: number
  categoryId: number
  serviceName: string
  categoryName: string
  customerPrice: number
  commissionPercent: number
  commissionAmount: number
  partnerTakeHome: number
}

export interface ProviderProfile {
  id: number
  userId: string
  businessName: string
  description: string
  address: string
  postalAddress: PostalAddress
  latitude: number
  longitude: number
  serviceRadiusKm: number
  verificationStatus: string
  averageRating: number
  isAvailable: boolean
  isActive: boolean
  rateCardAcceptedAtUtc: string | null
  commissionPercent: number
  identityDocumentType: string | null
  identityDocumentNumber: string | null
  identityDocumentFileName: string | null
  categories: ProviderCategoryExperience[]
  services: ProviderOfferedService[]
  profileVersion: number
  submittedAtUtc: string | null
  isResubmission: boolean
  rejectionReason: string | null
  revision: ProviderRevision | null
  account: AccountProfile | null
  verificationHistory: ProviderVerificationEvent[] | null
}

export interface ProviderRevision {
  status: 'Draft' | 'PendingVerification'
  requiresReview: boolean
  fullName: string | null
  businessName: string
  address: string
  postalAddress: PostalAddress
  latitude: number
  longitude: number
  rateCardAcceptedAtUtc: string | null
  identityDocumentType: string | null
  identityDocumentNumber: string | null
  identityDocumentFileName: string | null
  hasNewIdentityDocument: boolean
  categories: ProviderCategoryExperience[]
  services: ProviderOfferedService[]
}

export interface ProviderVerificationEvent {
  id: number
  action: 'Submitted' | 'Approved' | 'Rejected' | 'Suspended'
  isRevision: boolean
  reason: string | null
  actorName: string
  occurredAtUtc: string
}

export interface UpdateProviderProfileRequest {
  businessName: string
  description: string
  address: PostalAddress
  serviceRadiusKm: number
  isAvailable: boolean
}

export interface AdminProviderSummary {
  id: number
  businessName: string
  address: string
  verificationStatus: string
  isActive: boolean
  offeredServiceCount: number
  profileVersion: number
  hasPendingRevision: boolean
  isResubmission: boolean
  submittedAtUtc: string | null
}

export function getOwnProviderProfile(token: string): Promise<ProviderProfile> {
  return sendJson('/api/providers/me', { token })
}

export function updateOwnProviderProfile(
  token: string,
  request: UpdateProviderProfileRequest,
): Promise<ProviderProfile> {
  return sendJson('/api/providers/me', { method: 'PUT', token, body: request })
}

export function updateOwnProviderIdentity(
  token: string,
  request: { documentType: string; documentNumber: string; file?: File | null },
): Promise<ProviderProfile> {
  const body = new FormData()
  body.append('documentType', request.documentType)
  body.append('documentNumber', request.documentNumber)
  if (request.file) {
    body.append('file', request.file)
  }

  return sendFormData('/api/providers/me/identity', { method: 'PUT', token, body })
}

export function downloadOwnIdentityDocument(token: string) {
  return downloadFile('/api/providers/me/identity-document', token)
}

export function downloadAdminIdentityDocument(token: string, providerId: number) {
  return downloadFile(`/api/admin/providers/${providerId}/identity-document`, token)
}

export function downloadAdminRevisionDocument(token: string, providerId: number) {
  return downloadFile(`/api/admin/providers/${providerId}/revision/identity-document`, token)
}

export function addOwnProviderServices(
  token: string,
  request: { serviceIds: number[]; experienceYears: number },
): Promise<ProviderProfile> {
  return sendJson('/api/providers/me/services/batch', { method: 'POST', token, body: request })
}

export function removeOwnProviderService(token: string, offeredServiceId: number): Promise<ProviderProfile> {
  return sendJson(`/api/providers/me/services/${offeredServiceId}`, { method: 'DELETE', token })
}

export function removeOwnPendingService(token: string, serviceId: number): Promise<ProviderProfile> {
  return sendJson(`/api/providers/me/pending-services/${serviceId}`, { method: 'DELETE', token })
}

export function updateOwnProviderExperience(
  token: string,
  categoryId: number,
  experienceYears: number,
): Promise<ProviderProfile> {
  return sendJson(`/api/providers/me/categories/${categoryId}`, {
    method: 'PUT',
    token,
    body: { experienceYears },
  })
}

export function discardOwnProviderRevision(token: string): Promise<ProviderProfile> {
  return sendJson('/api/providers/me/revision', { method: 'DELETE', token })
}

export function acceptOwnRateCard(token: string): Promise<ProviderProfile> {
  return sendJson('/api/providers/me/accept-rate-card', { method: 'POST', token })
}

export function submitOwnProviderProfile(token: string): Promise<ProviderProfile> {
  return sendJson('/api/providers/me/submit-verification', { method: 'POST', token })
}

export function listAdminProviders(
  token: string,
  verificationStatus?: string,
): Promise<AdminProviderSummary[]> {
  const query = verificationStatus ? `?verificationStatus=${encodeURIComponent(verificationStatus)}` : ''
  return sendJson(`/api/admin/providers${query}`, { token })
}

export function getAdminProvider(token: string, providerId: number): Promise<ProviderProfile> {
  return sendJson(`/api/admin/providers/${providerId}`, { token })
}

export function updateProviderVerification(
  token: string,
  providerId: number,
  request: { status: string; profileVersion: number; reason?: string },
): Promise<ProviderProfile> {
  return sendJson(`/api/admin/providers/${providerId}/verification`, {
    method: 'PATCH',
    token,
    body: request,
  })
}
