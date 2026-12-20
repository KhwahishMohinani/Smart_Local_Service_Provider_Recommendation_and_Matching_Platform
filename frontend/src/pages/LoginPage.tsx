import { useState, type FormEvent } from 'react'
import { Link, Navigate, useNavigate } from 'react-router-dom'
import { useAuth } from '../auth/useAuth'
import { PasswordField } from '../components/PasswordField'

const DEMO_ACCOUNTS = [
  { label: 'Admin', email: 'admin@company.com' },
  { label: 'Provider', email: 'provider@company.com' },
  { label: 'Customer', email: 'customer@company.com' },
]

export function LoginPage() {
  const { isAuthenticated, login } = useAuth()
  const navigate = useNavigate()
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState('')
  const [isSubmitting, setIsSubmitting] = useState(false)

  if (isAuthenticated) {
    return <Navigate to="/dashboard" replace />
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setError('')
    setIsSubmitting(true)

    try {
      await login({ email, password })
      navigate('/dashboard')
    } catch (loginError) {
      setError(loginError instanceof Error ? loginError.message : 'Login failed.')
    } finally {
      setIsSubmitting(false)
    }
  }

  function fillDemoAccount(demoEmail: string) {
    setEmail(demoEmail)
    setPassword('P@55word12345')
    setError('')
  }

  return (
    <main className="auth-shell">
      <section className="auth-panel">
        <p className="eyebrow">Smart Local Service</p>
        <h1>Sign in to continue</h1>
        <p className="lede">Find, book, and manage trusted local professionals from one place.</p>

        <form className="auth-form" onSubmit={handleSubmit}>
          <label>
            Email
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

          {error ? <p className="form-error" role="alert">{error}</p> : null}

          <button type="submit" disabled={isSubmitting}>
            {isSubmitting ? 'Signing in...' : 'Sign in'}
          </button>
        </form>

        <p className="switch-auth">
          Need an account? <Link to="/register">Create one</Link>
        </p>

        <div className="demo-accounts">
          <p>Demo accounts</p>
          <div className="demo-account-list">
            {DEMO_ACCOUNTS.map((account) => (
              <button
                key={account.email}
                type="button"
                className="demo-account"
                onClick={() => fillDemoAccount(account.email)}
              >
                {account.label}
              </button>
            ))}
          </div>
        </div>
      </section>
    </main>
  )
}
