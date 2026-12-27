import type { ServiceRequestStatus } from '../api/serviceRequestApi'

export function formatPreferredSlot(preferredDate: string, preferredTime: string): string {
  const date = new Date(`${preferredDate}T${normalizeTime(preferredTime)}`)
  if (Number.isNaN(date.getTime())) {
    return `${preferredDate} · ${preferredTime}`
  }

  return date.toLocaleString('en-IN', {
    day: 'numeric',
    month: 'short',
    year: 'numeric',
    hour: 'numeric',
    minute: '2-digit',
  })
}

export function formatSlotParts(preferredDate: string, preferredTime: string): { date: string; time: string } {
  const date = new Date(`${preferredDate}T${normalizeTime(preferredTime)}`)
  if (Number.isNaN(date.getTime())) {
    return { date: preferredDate, time: preferredTime }
  }

  return {
    date: date.toLocaleDateString('en-IN', { day: 'numeric', month: 'short', year: 'numeric' }),
    time: date.toLocaleTimeString('en-IN', { hour: 'numeric', minute: '2-digit' }),
  }
}

/**
 * Formats a platform-local timestamp such as a booking slot (sent without a time zone).
 */
export function formatLocalDateTime(value: string): string {
  const [datePart, timePart = '00:00:00'] = value.split('T')
  return formatPreferredSlot(datePart, timePart)
}

/**
 * Formats a UTC timestamp in the platform's time zone, so it lines up with slot times.
 */
export function formatUtcDateTime(value: string): string {
  const hasZone = /(Z|[+-]\d{2}:\d{2})$/.test(value)
  return new Date(hasZone ? value : `${value}Z`).toLocaleString('en-IN', {
    timeZone: 'Asia/Kolkata',
    day: 'numeric',
    month: 'short',
    year: 'numeric',
    hour: 'numeric',
    minute: '2-digit',
  })
}

export function formatSlotRange(slotStart: string, slotEnd: string): string {
  const [startDate] = slotStart.split('T')
  const [endDate, endTime = '00:00:00'] = slotEnd.split('T')
  if (startDate !== endDate) {
    return `${formatLocalDateTime(slotStart)} – ${formatLocalDateTime(slotEnd)}`
  }

  const end = new Date(`${endDate}T${normalizeTime(endTime)}`).toLocaleTimeString('en-IN', {
    hour: 'numeric',
    minute: '2-digit',
  })
  return `${formatLocalDateTime(slotStart)} – ${end}`
}

export function toTimeInputValue(preferredTime: string): string {
  return normalizeTime(preferredTime).slice(0, 5)
}

/**
 * The request can still be edited or cancelled: nobody has accepted it yet.
 */
export function isChangeableRequest(status: ServiceRequestStatus): boolean {
  return status === 'Matching' || status === 'NoProviderFound'
}

/**
 * The slot passed before any provider accepted, so the customer can only start a new request.
 */
export function isExpiredRequest(status: ServiceRequestStatus): boolean {
  return status === 'Expired'
}

function normalizeTime(preferredTime: string): string {
  return preferredTime.length === 5 ? `${preferredTime}:00` : preferredTime
}
