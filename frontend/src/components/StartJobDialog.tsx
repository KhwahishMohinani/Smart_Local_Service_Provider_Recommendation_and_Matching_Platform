import { useEffect, useId, useState, type FormEvent } from 'react'
import { TextField } from './TextField'

interface StartJobDialogProps {
  customerName: string
  isBusy: boolean
  error: string
  onConfirm: (otp: string) => void
  onCancel: () => void
}

export function StartJobDialog({ customerName, isBusy, error, onConfirm, onCancel }: StartJobDialogProps) {
  const titleId = useId()
  const [otp, setOtp] = useState('')
  const trimmedOtp = otp.trim()
  const canSubmit = /^\d{4}$/.test(trimmedOtp)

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

    onConfirm(trimmedOtp)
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
        <h2 id={titleId}>Start this job</h2>
        <p>Ask {customerName} for the 4-digit start code shown on their booking.</p>
        <form className="stack-form" onSubmit={handleSubmit}>
          <TextField
            label="Start code"
            name="startOtp"
            value={otp}
            onChange={(value) => setOtp(value.replace(/\D/g, '').slice(0, 4))}
            inputMode="numeric"
            maxLength={4}
            autoComplete="one-time-code"
            required
          />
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
              {isBusy ? 'Please wait...' : 'Start job'}
            </button>
          </div>
        </form>
      </div>
    </div>
  )
}
