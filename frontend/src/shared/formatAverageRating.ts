import { MAX_STARS } from './ratingRules'

export function formatAverageRating(averageRating: number): string {
  if (averageRating <= 0) {
    return '—'
  }

  return averageRating.toFixed(2)
}

export function formatAverageRatingLabel(averageRating: number): string {
  if (averageRating <= 0) {
    return 'No ratings yet'
  }

  return `${averageRating.toFixed(2)} out of ${MAX_STARS}`
}
