import type { HTMLAttributes } from 'react'
import { RequiredLabel } from './RequiredLabel'

interface TextFieldProps {
  label: string
  name: string
  value: string
  onChange: (value: string) => void
  onBlur?: () => void
  type?: 'text' | 'email' | 'tel'
  autoComplete?: string
  inputMode?: HTMLAttributes<HTMLInputElement>['inputMode']
  maxLength?: number
  required?: boolean
  error?: string
}

export function TextField({
  label,
  name,
  value,
  onChange,
  onBlur,
  type = 'text',
  autoComplete,
  inputMode,
  maxLength,
  required = false,
  error,
}: TextFieldProps) {
  return (
    <label>
      {required ? <RequiredLabel>{label}</RequiredLabel> : label}
      <input
        type={type}
        name={name}
        autoComplete={autoComplete}
        inputMode={inputMode}
        value={value}
        onChange={(event) => onChange(event.target.value)}
        onBlur={onBlur}
        maxLength={maxLength}
        required={required}
        aria-invalid={error ? true : undefined}
      />
      {error ? <span className="form-error">{error}</span> : null}
    </label>
  )
}
