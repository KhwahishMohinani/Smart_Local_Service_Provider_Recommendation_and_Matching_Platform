import { useState, type FormEvent } from 'react'
import { Link, Navigate, useLocation, useNavigate, type Location } from 'react-router-dom'
import { useAuth } from '../auth/useAuth'
import { resolveReturnPath } from '../auth/returnPath'
import { AuthPanel } from '../components/AuthPanel'
import { PasswordField } from '../components/PasswordField'
import { RequiredLabel } from '../components/RequiredLabel'

export function LoginPage() {
  const { isAuthenticated, login } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()
  const loginState = location.state as { from?: Location; passwordReset?: boolean } | null
  const wasPasswordReset = Boolean(loginState?.passwordReset)
  const returnPath = resolveReturnPath(loginState?.from)
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState('')
  const [isSubmitting, setIsSubmitting] = useState(false)

  if (isAuthenticated) {
    return <Navigate to={returnPath} replace />
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setError('')
    setIsSubmitting(true)

    try {
      await login({ email, password })
      navigate(returnPath, { replace: true })
    } catch (loginError) {
      setError(loginError instanceof Error ? loginError.message : 'Login failed.')
    } finally {
      setIsSubmitting(false)
    }
  }

  return (
    <AuthPanel
      title="Sign in to continue"
      description="Find, book, and manage trusted local professionals from one place."
    >
      {wasPasswordReset ? (
        <p className="form-success" role="status">
          Your password was reset. Sign in with your new password.
        </p>
      ) : null}

      <form className="auth-form" onSubmit={handleSubmit}>
        <label>
          <RequiredLabel>Email</RequiredLabel>
          <input
            type="email"
            name="email"
            autoComplete="username"
            value={email}
            onChange={(event) => setEmail(event.target.value)}
            required
          />
        </label>

        <PasswordField
          label="Password"
          name="password"
          autoComplete="current-password"
          value={password}
          onChange={setPassword}
          required
        />

        <p className="forgot-password-link">
          <Link to="/forgot-password" state={{ email }}>
            Forgot password?
          </Link>
        </p>

        {error ? <p className="form-error" role="alert">{error}</p> : null}

        <button type="submit" disabled={isSubmitting}>
          {isSubmitting ? 'Signing in...' : 'Sign in'}
        </button>
      </form>

      <p className="switch-auth">
        Need an account? <Link to="/register">Create one</Link>
      </p>
    </AuthPanel>
  )
}