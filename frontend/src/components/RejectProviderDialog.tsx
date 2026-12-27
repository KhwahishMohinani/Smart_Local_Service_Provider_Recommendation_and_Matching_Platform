import { useEffect, useId, useState, type FormEvent } from 'react'
import { REJECTION_REASON_MAX_LENGTH } from '../providers/providerReview'
import { RequiredLabel } from './RequiredLabel'

interface RejectProviderDialogProps {
  isRevision: boolean
  isBusy: boolean
  error: string
  onConfirm: (reason: string) => void
  onCancel: () => void
}

export function RejectProviderDialog({ isRevision, isBusy, error, onConfirm, onCancel }: RejectProviderDialogProps) {
  const titleId = useId()
  const [reason, setReason] = useState('')

  useEffect(() => {
    function handleKeyDown(event: KeyboardEvent) {
      if (event.key === 'Escape' && !isBusy) {
        onCancel()
      }
    }

    document.addEventListener('keydown', handleKeyDown)
    return () => document.removeEventListener('keydown', handleKeyDown)
  }, [isBusy, onCancel])

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (reason.trim() && !isBusy) {
      onConfirm(reason.trim())
    }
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
        <h2 id={titleId}>{isRevision ? 'Reject these changes' : 'Reject this provider'}</h2>
        <p>
          {isRevision
            ? 'The changes will be discarded and the approved profile stays live.'
            : 'The provider will see this reason and can fix their profile and resubmit.'}
        </p>
        <form className="stack-form" onSubmit={handleSubmit}>
          <label>
            <RequiredLabel>Reason</RequiredLabel>
            <textarea
              value={reason}
              maxLength={REJECTION_REASON_MAX_LENGTH}
              onChange={(event) => setReason(event.target.value)}
              placeholder="Tell the provider what needs to change"
              required
              autoFocus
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
            <button type="submit" disabled={isBusy || !reason.trim()}>
              {isBusy ? 'Please wait...' : 'Reject'}
            </button>
          </div>
        </form>
      </div>
    </div>
  )
}
