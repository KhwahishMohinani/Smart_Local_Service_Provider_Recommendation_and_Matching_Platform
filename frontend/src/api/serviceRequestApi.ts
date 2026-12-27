import { sendJson } from './http'

export type ServiceRequestStatus = 'Open' | 'Cancelled'

export interface ServiceRequest {
  id: number
  serviceId: number
  serviceName: string
  categoryId: number
  categoryName: string
  customerPrice: number
  description: string
  address: string
  preferredDate: string
  preferredTime: string
  status: ServiceRequestStatus
  createdAtUtc: string
}

export interface SaveServiceRequest {
  serviceId: number
  description: string
  address: string
  preferredDate: string
  preferredTime: string
}

export interface RecommendedProvider {
  providerId: number
  businessName: string
  description: string
  distanceKm: number
  serviceRadiusKm: number
  averageRating: number
  hasRating: boolean
  experienceYears: number
  price: number
  matchScore: number
  reasons: string[]
}

export function getServiceRequestRecommendations(
  token: string,
  requestId: number,
): Promise<RecommendedProvider[]> {
  return sendJson(`/api/service-requests/${requestId}/recommendations`, { token })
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
