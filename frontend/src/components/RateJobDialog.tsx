import { useEffect, useId, useRef, useState, type FormEvent } from 'react'
import { COMMENT_MAX_LENGTH, hasValidStars, MAX_STARS, MIN_STARS } from '../shared/ratingRules'
import { RequiredLabel } from './RequiredLabel'
import { StarRatingInput } from './StarRating'

interface RateJobDialogProps {
  providerBusinessName: string
  serviceName: string
  isBusy: boolean
  error: string
  /** Returns the element to focus on close when the element that opened the dialog is gone. Pass a stable callback. */
  getFallbackFocus: () => HTMLElement | null
  onConfirm: (stars: number, comment: string) => void
  onCancel: () => void
}

export function RateJobDialog({
  providerBusinessName,
  serviceName,
  isBusy,
  error,
  getFallbackFocus,
  onConfirm,
  onCancel,
}: RateJobDialogProps) {
  const titleId = useId()
  const dialogRef = useRef<HTMLDivElement>(null)
  const [stars, setStars] = useState(0)
  const [comment, setComment] = useState('')
  const canSubmit = hasValidStars(stars)

  useEffect(() => {
    const trigger = document.activeElement instanceof HTMLElement ? document.activeElement : null
    dialogRef.current?.querySelector<HTMLElement>('[role="radio"][tabindex="0"]')?.focus()

    return () => {
      const target = trigger?.isConnected ? trigger : getFallbackFocus()
      target?.focus()
    }
  }, [getFallbackFocus])

  // Disabling the controls while saving drops focus, so bring it back after a failed save.
  useEffect(() => {
    const dialog = dialogRef.current
    if (error && !isBusy && dialog && !dialog.contains(document.activeElement)) {
      dialog.querySelector<HTMLElement>('button[type="submit"]')?.focus()
    }
  }, [error, isBusy])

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
        ref={dialogRef}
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
            <p className="field-hint">
              {canSubmit ? `${stars} out of ${MAX_STARS} stars` : `Choose ${MIN_STARS} to ${MAX_STARS} stars.`}
            </p>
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
