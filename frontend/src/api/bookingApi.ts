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
  partnerTakeHome: number | null
  status: string
  providerProfileId: number
  providerBusinessName: string
  customerName: string
  matchScore: number
  matchReasons: string[]
  createdAtUtc: string
  updatedAtUtc: string
  startWindowOpensAt: string
  startWindowClosesAt: string
  isStartWindowOpen: boolean
  hasStartWindowClosed: boolean
  isStartOtpLocked: boolean
  startOtp: string | null
  startedAtUtc: string | null
  paymentStatus: string | null
  paidAtUtc: string | null
  customerRatingStars: number | null
  customerRatingComment: string | null
  canRate: boolean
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

export function regenerateStartCode(token: string, bookingId: number): Promise<Booking> {
  return sendJson(`/api/bookings/${bookingId}/start-code`, { method: 'POST', token })
}

export function rateOwnBooking(
  token: string,
  bookingId: number,
  stars: number,
  comment: string,
): Promise<Booking> {
  return sendJson(`/api/bookings/${bookingId}/rating`, {
    method: 'POST',
    token,
    body: { stars, comment },
  })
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

export function startProviderBooking(token: string, bookingId: number, otp: string): Promise<Booking> {
  return sendJson(`/api/providers/me/bookings/${bookingId}/start`, { method: 'POST', token, body: { otp } })
}

export function updateProviderBookingStatus(token: string, bookingId: number, status: string): Promise<Booking> {
  return sendJson(`/api/providers/me/bookings/${bookingId}/status`, { method: 'PATCH', token, body: { status } })
}

export function markProviderBookingPaid(token: string, bookingId: number): Promise<Booking> {
  return sendJson(`/api/providers/me/bookings/${bookingId}/mark-paid`, { method: 'POST', token })
}

export function getAdminBooking(token: string, bookingId: number): Promise<Booking> {
  return sendJson(`/api/admin/bookings/${bookingId}`, { token })
}

export function getAdminUnpaidBookings(token: string): Promise<Booking[]> {
  return sendJson('/api/admin/bookings/unpaid', { token })
}

export function markAdminBookingPaid(token: string, bookingId: number): Promise<Booking> {
  return sendJson(`/api/admin/bookings/${bookingId}/mark-paid`, { method: 'POST', token })
}

export function isUnpaidCompleted(status: string, paymentStatus: string | null): boolean {
  return status === 'Completed' && paymentStatus !== 'Paid'
}

export function hasUnpaidCompletedBooking(bookings: Booking[]): boolean {
  return bookings.some((booking) => isUnpaidCompleted(booking.status, booking.paymentStatus))
}
