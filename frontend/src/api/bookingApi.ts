import { sendJson } from './http'

export interface BookingStatusChange {
  fromStatus: string | null
  toStatus: string
  changedBy: string
  changedAtUtc: string
}

export interface Booking {
  id: number
  serviceRequestId: number
  serviceName: string
  categoryName: string
  description: string
  address: string
  slotStart: string
  slotEnd: string
  price: number
  status: string
  providerProfileId: number
  providerBusinessName: string
  customerName: string
  matchScore: number
  matchReasons: string[]
  createdAtUtc: string
  updatedAtUtc: string
  history: BookingStatusChange[]
}

export interface ProviderOffer {
  offerId: number
  serviceRequestId: number
  serviceName: string
  categoryName: string
  description: string
  address: string
  distanceKm: number
  preferredDate: string
  preferredTime: string
  price: number
  offeredAtUtc: string
  expiresAtUtc: string
  remainingSeconds: number
}

export function getOwnBookings(token: string): Promise<Booking[]> {
  return sendJson('/api/bookings/my-bookings', { token })
}

export function cancelOwnBooking(token: string, bookingId: number): Promise<Booking> {
  return sendJson(`/api/bookings/${bookingId}/cancel`, { method: 'POST', token })
}

export function getProviderOffers(token: string): Promise<ProviderOffer[]> {
  return sendJson('/api/providers/me/offers', { token })
}

export function acceptProviderOffer(token: string, offerId: number): Promise<Booking> {
  return sendJson(`/api/providers/me/offers/${offerId}/accept`, { method: 'POST', token })
}

export function declineProviderOffer(token: string, offerId: number): Promise<void> {
  return sendJson(`/api/providers/me/offers/${offerId}/decline`, { method: 'POST', token })
}

export function getProviderBookings(token: string): Promise<Booking[]> {
  return sendJson('/api/providers/me/bookings', { token })
}

export function updateProviderBookingStatus(token: string, bookingId: number, status: string): Promise<Booking> {
  return sendJson(`/api/providers/me/bookings/${bookingId}/status`, { method: 'PATCH', token, body: { status } })
}
