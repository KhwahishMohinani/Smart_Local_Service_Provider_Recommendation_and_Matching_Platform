import { useId, useLayoutEffect, useRef, useState } from 'react'
import { StarRatingDisplay } from './StarRating'

interface BookingRatingCellProps {
  stars: number | null
  comment: string | null
  emptyHint?: string
  showFullComment?: boolean
}

export function BookingRatingCell({
  stars,
  comment,
  emptyHint = '—',
  showFullComment = false,
}: BookingRatingCellProps) {
  if (stars === null) {
    return <span className="field-hint">{emptyHint}</span>
  }

  return (
    <div className="booking-rating">
      <StarRatingDisplay stars={stars} />
      {comment && showFullComment ? <p className="field-hint booking-rating-comment">{comment}</p> : null}
      {comment && !showFullComment ? <RatingComment comment={comment} /> : null}
    </div>
  )
}

function RatingComment({ comment }: { comment: string }) {
  const commentId = useId()
  const commentRef = useRef<HTMLParagraphElement>(null)
  const [isExpanded, setIsExpanded] = useState(false)
  const [isClamped, setIsClamped] = useState(false)

  useLayoutEffect(() => {
    const element = commentRef.current
    if (!element || isExpanded) {
      return
    }

    const measure = () => setIsClamped(element.scrollHeight > element.clientHeight + 1)
    measure()
    const observer = new ResizeObserver(measure)
    observer.observe(element)
    return () => observer.disconnect()
  }, [comment, isExpanded])

  return (
    <>
      <p
        id={commentId}
        ref={commentRef}
        className={isExpanded ? 'field-hint booking-rating-comment' : 'field-hint booking-rating-comment is-clamped'}
      >
        {comment}
      </p>
      {isClamped || isExpanded ? (
        <button
          type="button"
          className="text-button booking-rating-toggle"
          aria-controls={commentId}
          aria-expanded={isExpanded}
          onClick={() => setIsExpanded((expanded) => !expanded)}
        >
          {isExpanded ? 'Show less' : 'Show more'}
        </button>
      ) : null}
    </>
  )
}
