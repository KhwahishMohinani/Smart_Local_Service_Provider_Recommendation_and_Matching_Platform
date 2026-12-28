export function toDateKey(date: Date): string {
  const month = String(date.getMonth() + 1).padStart(2, '0')
  const day = String(date.getDate()).padStart(2, '0')
  return `${date.getFullYear()}-${month}-${day}`
}

export function toMonthKey(date: Date): string {
  return toDateKey(date).slice(0, 7)
}

export function getDateKey(localDateTime: string): string {
  return localDateTime.slice(0, 10)
}

export function formatMonth(monthKey: string): string {
  return new Date(`${monthKey}-01T00:00:00`).toLocaleDateString('en-IN', { month: 'long', year: 'numeric' })
}

export function formatDay(dateKey: string): string {
  return new Date(`${dateKey}T00:00:00`).toLocaleDateString('en-IN', {
    weekday: 'short',
    day: 'numeric',
    month: 'short',
  })
}

export function formatTime(localDateTime: string): string {
  return new Date(localDateTime).toLocaleTimeString('en-IN', { hour: 'numeric', minute: '2-digit' })
}

export function describeDay(dateKey: string, today: Date): string {
  if (dateKey === toDateKey(today)) {
    return 'Today'
  }

  const tomorrow = new Date(today)
  tomorrow.setDate(today.getDate() + 1)
  return dateKey === toDateKey(tomorrow) ? 'Tomorrow' : formatDay(dateKey)
}
