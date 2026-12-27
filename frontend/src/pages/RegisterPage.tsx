import { useState, type FormEvent } from 'react'
import { Link, Navigate, useNavigate } from 'react-router-dom'
import type { RegisterRequest } from '../api/authApi'
import { useAuth } from '../auth/useAuth'
import { PasswordField } from '../components/PasswordField'
import { RequiredLabel } from '../components/RequiredLabel'
import { TextField } from '../components/TextField'
import { FULL_NAME_MAX_LENGTH, MOBILE_NUMBER_MAX_LENGTH, PASSWORD_HINT, useRegisterForm } from './useRegisterForm'

export function RegisterPage() {
  const { isAuthenticated, register } = useAuth()
  const navigate = useNavigate()
  const form = useRegisterForm()
  const [error, setError] = useState('')
  const [isSubmitting, setIsSubmitting] = useState(false)

  if (isAuthenticated) {
    return <Navigate to="/dashboard" replace />
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setError('')

    if (!form.validateAll()) {
      return
    }

    setIsSubmitting(true)

    try {
      await register(form.toRequest())
      navigate('/dashboard')
    } catch (registerError) {
      setError(registerError instanceof Error ? registerError.message : 'Registration failed.')
    } finally {
      setIsSubmitting(false)
    }
  }

  return (
    <main className="auth-shell">
      <section className="auth-panel">
        <p className="eyebrow">Smart Local Service</p>
        <h1>Create an account</h1>
        <p className="lede">Register as a customer or a service provider to get started.</p>

        <form className="auth-form" onSubmit={handleSubmit} noValidate>
          <TextField
            label="Full name"
            name="fullName"
            autoComplete="name"
            value={form.values.fullName}
            onChange={(value) => form.setField('fullName', value)}
            onBlur={() => form.validateField('fullName')}
            maxLength={FULL_NAME_MAX_LENGTH}
            required
            error={form.errors.fullName}
          />

          <TextField
            label="Email"
            name="email"
            type="email"
            autoComplete="username"
            value={form.values.email}
            onChange={(value) => form.setField('email', value)}
            onBlur={() => form.validateField('email')}
            required
            error={form.errors.email}
          />

          <TextField
            label="Mobile number"
            name="mobileNumber"
            type="tel"
            autoComplete="tel"
            inputMode="tel"
            value={form.values.mobileNumber}
            onChange={(value) => form.setField('mobileNumber', value)}
            onBlur={() => form.validateField('mobileNumber')}
            maxLength={MOBILE_NUMBER_MAX_LENGTH}
            required
            error={form.errors.mobileNumber}
          />

          <PasswordField
            label="Password"
            name="password"
            autoComplete="new-password"
            value={form.values.password}
            onChange={(value) => form.setField('password', value)}
            onBlur={() => form.validateField('password')}
            required
            error={form.errors.password}
            hint={PASSWORD_HINT}
          />

          <label>
            <RequiredLabel>I am a</RequiredLabel>
            <select
              value={form.role}
              onChange={(event) => form.setRole(event.target.value as RegisterRequest['role'])}
              required
            >
              <option value="Customer">Customer</option>
              <option value="Provider">Service provider</option>
            </select>
          </label>

          {error ? <p className="form-error" role="alert">{error}</p> : null}

          <button type="submit" disabled={isSubmitting}>
            {isSubmitting ? 'Creating account...' : 'Create account'}
          </button>
        </form>

        <p className="switch-auth">
          Already registered? <Link to="/login">Sign in</Link>
        </p>
      </section>
    </main>
  )
}
