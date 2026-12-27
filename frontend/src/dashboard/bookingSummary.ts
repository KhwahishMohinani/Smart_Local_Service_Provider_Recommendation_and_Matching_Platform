import type { Booking } from '../api/bookingApi'

export function bySoonestSlot(first: Booking, second: Booking): number {
  return first.slotStart.localeCompare(second.slotStart)
}

export function byLatestSlot(first: Booking, second: Booking): number {
  return second.slotStart.localeCompare(first.slotStart)
}

export function isCompleted(booking: Booking): boolean {
  return booking.status === 'Completed'
}

export function isUpcoming(booking: Booking): boolean {
  return booking.status === 'Accepted' || booking.status === 'InProgress'
}

export function findNextBooking(bookings: Booking[]): Booking | null {
  const upcoming = bookings.filter(isUpcoming).sort(bySoonestSlot)
  return upcoming.find((booking) => booking.status === 'InProgress') ?? upcoming[0] ?? null
}

export function sumPrices(bookings: Booking[]): number {
  return bookings.reduce((total, booking) => total + booking.price, 0)
}

export function replaceBooking(bookings: Booking[], updated: Booking): Booking[] {
  return bookings.map((booking) => (booking.id === updated.id ? updated : booking))
}
