import type { PostalAddress } from '../address/postalAddress'
import { sendJson } from './http'

export type ServiceRequestStatus = 'Matching' | 'NoProviderFound' | 'Booked' | 'Cancelled' | 'Expired'

export interface MatchedProvider {
  bookingId: number
  businessName: string
  bookingStatus: string
  paymentStatus: string | null
  customerRatingStars: number | null
  customerRatingComment: string | null
  canRate: boolean
  matchScore: number
  reasons: string[]
}

export interface ServiceRequest {
  id: number
  serviceId: number
  serviceName: string
  categoryId: number
  categoryName: string
  customerPrice: number
  description: string
  address: string
  postalAddress: PostalAddress
  preferredDate: string
  preferredTime: string
  status: ServiceRequestStatus
  createdAtUtc: string
  matchedProvider: MatchedProvider | null
}

export interface SaveServiceRequest {
  serviceId: number
  description: string
  address: PostalAddress
  preferredDate: string
  preferredTime: string
}

export function getOwnServiceRequests(token: string): Promise<ServiceRequest[]> {
  return sendJson('/api/service-requests', { token })
}

export function getOwnServiceRequest(token: string, requestId: number): Promise<ServiceRequest> {
  return sendJson(`/api/service-requests/${requestId}`, { token })
}

export function createServiceRequest(token: string, request: SaveServiceRequest): Promise<ServiceRequest> {
  return sendJson('/api/service-requests', { method: 'POST', token, body: request })
}

export function updateServiceRequest(
  token: string,
  requestId: number,
  request: SaveServiceRequest,
): Promise<ServiceRequest> {
  return sendJson(`/api/service-requests/${requestId}`, { method: 'PUT', token, body: request })
}

export function cancelServiceRequest(token: string, requestId: number): Promise<ServiceRequest> {
  return sendJson(`/api/service-requests/${requestId}/cancel`, { method: 'POST', token })
}
