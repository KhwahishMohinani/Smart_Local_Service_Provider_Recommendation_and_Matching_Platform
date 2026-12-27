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

/**
 * Formats a platform-local timestamp such as a booking slot (sent without a time zone).
 */
export function formatLocalDateTime(value: string): string {
  const [datePart, timePart = '00:00:00'] = value.split('T')
  return formatPreferredSlot(datePart, timePart)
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

export function isActiveRequest(status: ServiceRequestStatus): boolean {
  return status === 'Matching' || status === 'NoProviderFound' || status === 'Booked'
}

function normalizeTime(preferredTime: string): string {
  return preferredTime.length === 5 ? `${preferredTime}:00` : preferredTime
}
