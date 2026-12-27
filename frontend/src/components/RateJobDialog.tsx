import { useEffect, useId, useState, type FormEvent } from 'react'
import { RequiredLabel } from './RequiredLabel'
import { StarRatingInput } from './StarRating'

const COMMENT_MAX_LENGTH = 500

interface RateJobDialogProps {
  providerBusinessName: string
  serviceName: string
  isBusy: boolean
  error: string
  onConfirm: (stars: number, comment: string) => void
  onCancel: () => void
}

export function RateJobDialog({
  providerBusinessName,
  serviceName,
  isBusy,
  error,
  onConfirm,
  onCancel,
}: RateJobDialogProps) {
  const titleId = useId()
  const [stars, setStars] = useState(0)
  const [comment, setComment] = useState('')
  const canSubmit = stars >= 1 && stars <= 5

  useEffect(() => {
    function handleKeyDown(event: KeyboardEvent) {
      if (event.key === 'Escape' && !isBusy) {
        onCancel()
      }
    }

    document.addEventListener('keydown', handleKeyDown)
    return () => {
      document.removeEventListener('keydown', handleKeyDown)
    }
  }, [isBusy, onCancel])

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (!canSubmit || isBusy) {
      return
    }

    onConfirm(stars, comment)
  }

  return (
    <div className="confirm-dialog-overlay" onClick={isBusy ? undefined : onCancel}>
      <div
        className="confirm-dialog form-dialog"
        role="dialog"
        aria-modal="true"
        aria-labelledby={titleId}
        onClick={(event) => event.stopPropagation()}
      >
        <h2 id={titleId}>Rate this job</h2>
        <p>
          How was {serviceName} with {providerBusinessName}?
        </p>
        <form className="stack-form" onSubmit={handleSubmit}>
          <div className="star-rating-field">
            <RequiredLabel>Rating</RequiredLabel>
            <StarRatingInput value={stars} onChange={setStars} disabled={isBusy} />
            <p className="field-hint">{stars === 0 ? 'Choose 1 to 5 stars.' : `${stars} out of 5 stars`}</p>
          </div>
          <label>
            Comment (optional)
            <textarea
              value={comment}
              maxLength={COMMENT_MAX_LENGTH}
              onChange={(event) => setComment(event.target.value)}
              placeholder="Anything you want the provider to know"
            />
          </label>
          {error ? (
            <p className="form-error" role="alert">
              {error}
            </p>
          ) : null}
          <div className="confirm-dialog-actions">
            <button type="button" className="secondary-button" onClick={onCancel} disabled={isBusy}>
              Cancel
            </button>
            <button type="submit" disabled={isBusy || !canSubmit}>
              {isBusy ? 'Please wait...' : 'Submit rating'}
            </button>
          </div>
        </form>
      </div>
    </div>
  )
}
