import { useId, useState, type ChangeEvent, type FocusEvent } from 'react'
import { RequiredLabel } from './RequiredLabel'

interface PasswordFieldProps {
  label: string
  name: string
  value: string
  autoComplete: string
  onChange: (value: string) => void
  onBlur?: (event: FocusEvent<HTMLInputElement>) => void
  required?: boolean
  minLength?: number
  pattern?: string
  title?: string
  error?: string
  hint?: string
}

export function PasswordField({
  label,
  name,
  value,
  autoComplete,
  onChange,
  onBlur,
  required = false,
  minLength,
  pattern,
  title,
  error,
  hint,
}: PasswordFieldProps) {
  const inputId = useId()
  const [isVisible, setIsVisible] = useState(false)

  function handleChange(event: ChangeEvent<HTMLInputElement>) {
    onChange(event.target.value)
  }

  function toggleVisibility() {
    setIsVisible((current) => !current)
  }

  return (
    <label htmlFor={inputId}>
      {required ? <RequiredLabel>{label}</RequiredLabel> : label}
      <span className="password-field">
        <input
          id={inputId}
          type={isVisible ? 'text' : 'password'}
          name={name}
          autoComplete={autoComplete}
          value={value}
          onChange={handleChange}
          onBlur={onBlur}
          required={required}
          minLength={minLength}
          pattern={pattern}
          title={title}
          aria-invalid={error ? true : undefined}
        />
        <button
          type="button"
          className="password-toggle"
          onClick={toggleVisibility}
          aria-label={isVisible ? 'Hide password' : 'Show password'}
          aria-pressed={isVisible}
        >
          {isVisible ? <EyeOffIcon /> : <EyeIcon />}
        </button>
      </span>
      {hint ? <span className="field-hint">{hint}</span> : null}
      {error ? <span className="form-error">{error}</span> : null}
    </label>
  )
}

function EyeIcon() {
  return (
    <svg viewBox="0 0 24 24" aria-hidden="true" focusable="false">
      <path
        d="M2.5 12s3.5-6.5 9.5-6.5S21.5 12 21.5 12s-3.5 6.5-9.5 6.5S2.5 12 2.5 12Z"
        fill="none"
        stroke="currentColor"
        strokeWidth="1.8"
      />
      <circle cx="12" cy="12" r="2.6" fill="none" stroke="currentColor" strokeWidth="1.8" />
    </svg>
  )
}

function EyeOffIcon() {
  return (
    <svg viewBox="0 0 24 24" aria-hidden="true" focusable="false">
      <path
        d="M3 3l18 18M9.9 5.7A10.6 10.6 0 0 1 12 5.5c6 0 9.5 6.5 9.5 6.5a16 16 0 0 1-3.2 3.8M6.2 6.7A16.4 16.4 0 0 0 2.5 12S6 18.5 12 18.5c1.4 0 2.7-.3 3.8-.8"
        fill="none"
        stroke="currentColor"
        strokeWidth="1.8"
        strokeLinecap="round"
      />
      <path
        d="M9.9 9.9A2.6 2.6 0 0 0 12 14.6a2.6 2.6 0 0 0 2.1-.9"
        fill="none"
        stroke="currentColor"
        strokeWidth="1.8"
        strokeLinecap="round"
      />
    </svg>
  )
}
