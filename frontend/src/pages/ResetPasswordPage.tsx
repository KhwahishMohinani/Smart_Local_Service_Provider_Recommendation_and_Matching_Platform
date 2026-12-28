import { useState, type FormEvent } from 'react'
import { Link, useNavigate, useSearchParams } from 'react-router-dom'
import { resetPassword } from '../api/authApi'
import { useAuth } from '../auth/useAuth'
import { AuthPanel } from '../components/AuthPanel'
import { PasswordField } from '../components/PasswordField'
import { PASSWORD_HINT, validatePassword } from '../validation/authCredentials'

export function ResetPasswordPage() {
  const [searchParams] = useSearchParams()
  const navigate = useNavigate()
  const { logout } = useAuth()
  const userId = searchParams.get('userId') ?? ''
  const token = searchParams.get('token') ?? ''
  const [password, setPassword] = useState('')
  const [confirmation, setConfirmation] = useState('')
  const [passwordError, setPasswordError] = useState('')
  const [confirmationError, setConfirmationError] = useState('')
  const [error, setError] = useState('')
  const [isSubmitting, setIsSubmitting] = useState(false)

  if (!userId || !token) {
    return (
      <AuthPanel title="This link isn't valid" description="Request a new link to reset your password.">
        <p className="switch-auth">
          <Link to="/forgot-password">Request a new link</Link>
        </p>
      </AuthPanel>
    )
  }

  function validate(): boolean {
    const nextPasswordError = validatePassword(password)
    const nextConfirmationError = password === confirmation ? '' : 'Passwords do not match.'
    setPasswordError(nextPasswordError)
    setConfirmationError(nextConfirmationError)
    return !nextPasswordError && !nextConfirmationError
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setError('')
    if (!validate()) {
      return
    }

    setIsSubmitting(true)
    try {
      await resetPassword({ userId, token, newPassword: password })
      logout()
      navigate('/login', { replace: true, state: { passwordReset: true } })
    } catch (resetError) {
      setError(resetError instanceof Error ? resetError.message : 'Could not reset your password.')
      setIsSubmitting(false)
    }
  }

  return (
    <AuthPanel title="Choose a new password" description="Enter a new password for your account.">
      <form className="auth-form" onSubmit={handleSubmit} noValidate>
        <PasswordField
          label="New password"
          name="newPassword"
          autoComplete="new-password"
          value={password}
          onChange={(value) => {
            setPassword(value)
            setPasswordError('')
          }}
          required
          error={passwordError}
          hint={PASSWORD_HINT}
        />
        <PasswordField
          label="Confirm password"
          name="confirmPassword"
          autoComplete="new-password"
          value={confirmation}
          onChange={(value) => {
            setConfirmation(value)
            setConfirmationError('')
          }}
          required
          error={confirmationError}
        />

        {error ? <p className="form-error" role="alert">{error}</p> : null}

        <button type="submit" disabled={isSubmitting}>
          {isSubmitting ? 'Saving...' : 'Reset password'}
        </button>
      </form>

      <p className="switch-auth">
        Link expired? <Link to="/forgot-password">Request a new one</Link>
      </p>
    </AuthPanel>
  )
}
