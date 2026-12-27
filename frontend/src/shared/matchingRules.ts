/** Mirrors MatchingTimeRules in the backend. */
export const MAX_BOOKING_DAYS_AHEAD = 4
export const OFFER_WINDOW_MINUTES = 15
export const CONFIRMATION_CUTOFF_MINUTES = 120
export const MINIMUM_LEAD_MINUTES = CONFIRMATION_CUTOFF_MINUTES + OFFER_WINDOW_MINUTES

/** Formats minutes such as "2 hours 15 minutes". */
export function formatDuration(totalMinutes: number): string {
  const hours = Math.floor(totalMinutes / 60)
  const minutes = totalMinutes % 60
  const parts: string[] = []
  if (hours > 0) {
    parts.push(hours === 1 ? '1 hour' : `${hours} hours`)
  }
  if (minutes > 0 || hours === 0) {
    parts.push(minutes === 1 ? '1 minute' : `${minutes} minutes`)
  }
  return parts.join(' ')
}
