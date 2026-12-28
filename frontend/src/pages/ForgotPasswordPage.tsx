import { useState, type FormEvent } from 'react'
import { Link, useLocation } from 'react-router-dom'
import { requestPasswordReset } from '../api/authApi'
import { AuthPanel } from '../components/AuthPanel'
import { TextField } from '../components/TextField'
import { PASSWORD_RESET_TOKEN_LIFETIME_MINUTES } from '../auth/passwordReset'
import { validateEmail } from '../validation/authCredentials'

export function ForgotPasswordPage() {
  const location = useLocation()
  const [email, setEmail] = useState<string>(() => (location.state as { email?: string } | null)?.email ?? '')
  const [fieldError, setFieldError] = useState('')
  const [error, setError] = useState('')
  const [isSubmitting, setIsSubmitting] = useState(false)
  const [isSent, setIsSent] = useState(false)

  function handleEmailChange(value: string) {
    setEmail(value)
    setFieldError('')
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setError('')
    const validationError = validateEmail(email)
    setFieldError(validationError)
    if (validationError) {
      return
    }

    setIsSubmitting(true)
    try {
      await requestPasswordReset(email.trim())
      setIsSent(true)
    } catch (requestError) {
      setError(requestError instanceof Error ? requestError.message : 'Could not send the reset link.')
    } finally {
      setIsSubmitting(false)
    }
  }

  return (
    <AuthPanel
      title={isSent ? 'Check your email' : 'Forgot your password?'}
      description={
        isSent
          ? `If an account exists for ${email.trim()}, we've sent a link to reset your password. The link expires in ${PASSWORD_RESET_TOKEN_LIFETIME_MINUTES} minutes.`
          : "Enter your email and we'll send you a link to reset your password."
      }
    >
      {isSent ? (
        <p className="switch-auth">
          Didn't get it? Check your spam folder or{' '}
          <button type="button" className="text-button" onClick={() => setIsSent(false)}>
            try again
          </button>
          .
        </p>
      ) : (
        <form className="auth-form" onSubmit={handleSubmit} noValidate>
          <TextField
            label="Email"
            name="email"
            type="email"
            autoComplete="username"
            value={email}
            onChange={handleEmailChange}
            required
            error={fieldError}
          />

          {error ? <p className="form-error" role="alert">{error}</p> : null}

          <button type="submit" disabled={isSubmitting}>
            {isSubmitting ? 'Sending...' : 'Send reset link'}
          </button>
        </form>
      )}

      <p className="switch-auth">
        <Link to="/login">Back to sign in</Link>
      </p>
    </AuthPanel>
  )
}
