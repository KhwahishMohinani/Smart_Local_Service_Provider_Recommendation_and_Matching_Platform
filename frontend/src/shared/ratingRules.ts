/** Mirrors BookingRating in the backend. */
export const MIN_STARS = 1
export const MAX_STARS = 5
export const COMMENT_MAX_LENGTH = 500

export const STAR_VALUES = Array.from({ length: MAX_STARS - MIN_STARS + 1 }, (_, index) => MIN_STARS + index)

export function hasValidStars(stars: number): boolean {
  return stars >= MIN_STARS && stars <= MAX_STARS
}
