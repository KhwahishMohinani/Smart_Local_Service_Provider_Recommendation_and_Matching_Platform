import { useId, useRef, useState, type KeyboardEvent } from 'react'
import { MAX_STARS, MIN_STARS, STAR_VALUES } from '../shared/ratingRules'

interface StarRatingDisplayProps {
  stars: number
}

export function StarRatingDisplay({ stars }: StarRatingDisplayProps) {
  return (
    <p className="star-rating star-rating-display" role="img" aria-label={`${stars} out of ${MAX_STARS} stars`}>
      {STAR_VALUES.map((value) => (
        <span key={value} className={value <= stars ? 'star-rating-star is-filled' : 'star-rating-star'} aria-hidden="true">
          {value <= stars ? '★' : '☆'}
        </span>
      ))}
    </p>
  )
}

interface StarRatingInputProps {
  value: number
  onChange: (stars: number) => void
  disabled?: boolean
}

export function StarRatingInput({ value, onChange, disabled = false }: StarRatingInputProps) {
  const groupId = useId()
  const starButtons = useRef<(HTMLButtonElement | null)[]>([])
  const [hoveredStars, setHoveredStars] = useState(0)
  const visibleStars = hoveredStars || value
  const focusableStar = value || MIN_STARS

  function handleKeyDown(event: KeyboardEvent<HTMLDivElement>) {
    if (disabled) {
      return
    }

    const nextStars = starsForKey(event.key, value)
    if (nextStars === null) {
      return
    }

    event.preventDefault()
    setHoveredStars(0)
    onChange(nextStars)
    starButtons.current[nextStars - MIN_STARS]?.focus()
  }

  return (
    <div
      className="star-rating star-rating-input"
      role="radiogroup"
      aria-labelledby={groupId}
      onKeyDown={handleKeyDown}
      onMouseLeave={() => setHoveredStars(0)}
    >
      <span id={groupId} className="visually-hidden">
        Star rating
      </span>
      {STAR_VALUES.map((stars) => (
        <button
          key={stars}
          ref={(button) => {
            starButtons.current[stars - MIN_STARS] = button
          }}
          type="button"
          className={stars <= visibleStars ? 'star-rating-star is-filled' : 'star-rating-star'}
          role="radio"
          aria-checked={value === stars}
          aria-label={`${stars} star${stars === 1 ? '' : 's'}`}
          tabIndex={stars === focusableStar ? 0 : -1}
          disabled={disabled}
          onMouseEnter={() => setHoveredStars(stars)}
          onClick={() => onChange(stars)}
        >
          {stars <= visibleStars ? '★' : '☆'}
        </button>
      ))}
    </div>
  )
}

function starsForKey(key: string, currentStars: number): number | null {
  switch (key) {
    case 'ArrowRight':
    case 'ArrowUp':
      return Math.min(MAX_STARS, currentStars + 1)
    case 'ArrowLeft':
    case 'ArrowDown':
      return Math.max(MIN_STARS, currentStars - 1)
    case 'Home':
      return MIN_STARS
    case 'End':
      return MAX_STARS
    default:
      return null
  }
}
