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

export function toTimeInputValue(preferredTime: string): string {
  return normalizeTime(preferredTime).slice(0, 5)
}

export function formatInr(amount: number): string {
  return amount.toLocaleString('en-IN', { minimumFractionDigits: 0, maximumFractionDigits: 2 })
}

export function isOpenRequest(status: string): boolean {
  return status === 'Open'
}

function normalizeTime(preferredTime: string): string {
  return preferredTime.length === 5 ? `${preferredTime}:00` : preferredTime
}
