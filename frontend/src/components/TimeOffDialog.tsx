import { useEffect, useId, type Dispatch, type FormEvent, type SetStateAction } from 'react'
import { RequiredLabel } from './RequiredLabel'

export interface TimeOffForm {
  startsAt: string
  endsAt: string
  reason: string
}

interface TimeOffDialogProps {
  form: TimeOffForm
  onChange: Dispatch<SetStateAction<TimeOffForm>>
  isSaving: boolean
  error: string
  onSubmit: (event: FormEvent<HTMLFormElement>) => void
  onCancel: () => void
}

export function TimeOffDialog({ form, onChange, isSaving, error, onSubmit, onCancel }: TimeOffDialogProps) {
  const titleId = useId()

  useEffect(() => {
    function handleKeyDown(event: KeyboardEvent) {
      if (event.key === 'Escape' && !isSaving) {
        onCancel()
      }
    }

    document.addEventListener('keydown', handleKeyDown)
    return () => {
      document.removeEventListener('keydown', handleKeyDown)
    }
  }, [isSaving, onCancel])

  return (
    <div className="confirm-dialog-overlay" onClick={isSaving ? undefined : onCancel}>
      <div
        className="confirm-dialog form-dialog"
        role="dialog"
        aria-modal="true"
        aria-labelledby={titleId}
        onClick={(event) => event.stopPropagation()}
      >
        <h2 id={titleId}>Add time off</h2>
        <form className="stack-form" onSubmit={onSubmit}>
          <div className="form-grid">
            <label>
              <RequiredLabel>From</RequiredLabel>
              <input
                type="datetime-local"
                step={3600}
                autoFocus
                value={form.startsAt}
                onChange={(event) => onChange((current) => ({ ...current, startsAt: event.target.value }))}
                required
              />
            </label>
            <label>
              <RequiredLabel>Until</RequiredLabel>
              <input
                type="datetime-local"
                step={3600}
                min={form.startsAt || undefined}
                value={form.endsAt}
                onChange={(event) => onChange((current) => ({ ...current, endsAt: event.target.value }))}
                required
              />
            </label>
          </div>
          <label>
            Reason (optional)
            <input
              value={form.reason}
              maxLength={200}
              onChange={(event) => onChange((current) => ({ ...current, reason: event.target.value }))}
              placeholder="e.g. Family function"
            />
          </label>
          {error ? (
            <p className="form-error" role="alert">
              {error}
            </p>
          ) : null}
          <div className="confirm-dialog-actions">
            <button type="button" className="secondary-button" onClick={onCancel} disabled={isSaving}>
              Cancel
            </button>
            <button type="submit" disabled={isSaving}>
              {isSaving ? 'Saving...' : 'Add time off'}
            </button>
          </div>
        </form>
      </div>
    </div>
  )
}
