export function averageRatingOf(stars: number[]): number {
  if (stars.length === 0) {
    return 0
  }

  const total = stars.reduce((sum, value) => sum + value, 0)
  return Math.round((total * 100) / stars.length) / 100
}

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

  return `${averageRating.toFixed(2)} out of 5`
}
