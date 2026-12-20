import { useState, type FormEvent } from 'react'
import { Link, Navigate, useNavigate } from 'react-router-dom'
import type { RegisterRequest } from '../api/authApi'
import { useAuth } from '../auth/useAuth'
import { PasswordField } from '../components/PasswordField'
import { RequiredLabel } from '../components/RequiredLabel'

const MOBILE_NUMBER_PATTERN = /^\+?[0-9]{10,15}$/
const PASSWORD_PATTERN = /^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^A-Za-z0-9]).{8,}$/

function sanitizeMobileNumber(value: string) {
  const hasLeadingPlus = value.trim().startsWith('+')
  const digits = value.replace(/\D/g, '').slice(0, 15)
  return hasLeadingPlus ? `+${digits}` : digits
}

function getMobileNumberError(value: string) {
  if (!value.trim()) {
    return 'Mobile number is required.'
  }

  if (!MOBILE_NUMBER_PATTERN.test(value.trim())) {
    return 'Enter a valid mobile number with 10 to 15 digits.'
  }

  return ''
}

function getPasswordError(value: string) {
  if (!value) {
    return 'Password is required.'
  }

  if (!PASSWORD_PATTERN.test(value)) {
    return 'Password must be at least 8 characters and include uppercase, lowercase, a number, and a symbol.'
  }

  return ''
}

function getFullNameError(value: string) {
  return value.trim() ? '' : 'Full name is required.'
}

function getEmailError(value: string) {
  if (!value.trim()) {
    return 'Email is required.'
  }

  if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(value.trim())) {
    return 'Enter a valid email address.'
  }

  return ''
}

export function RegisterPage() {
  const { isAuthenticated, register } = useAuth()
  const navigate = useNavigate()
  const [fullName, setFullName] = useState('')
  const [email, setEmail] = useState('')
  const [mobileNumber, setMobileNumber] = useState('')
  const [password, setPassword] = useState('')
  const [role, setRole] = useState<RegisterRequest['role']>('Customer')
  const [fullNameError, setFullNameError] = useState('')
  const [emailError, setEmailError] = useState('')
  const [mobileError, setMobileError] = useState('')
  const [passwordError, setPasswordError] = useState('')
  const [error, setError] = useState('')
  const [isSubmitting, setIsSubmitting] = useState(false)

  if (isAuthenticated) {
    return <Navigate to="/dashboard" replace />
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setError('')

    const nextFullNameError = getFullNameError(fullName)
    const nextEmailError = getEmailError(email)
    const nextMobileError = getMobileNumberError(mobileNumber)
    const nextPasswordError = getPasswordError(password)
    setFullNameError(nextFullNameError)
    setEmailError(nextEmailError)
    setMobileError(nextMobileError)
    setPasswordError(nextPasswordError)

    if (nextFullNameError || nextEmailError || nextMobileError || nextPasswordError) {
      return
    }

    setIsSubmitting(true)

    try {
      await register({
        fullName: fullName.trim(),
        email: email.trim(),
        mobileNumber: mobileNumber.trim(),
        password,
        role,
      })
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
          <label>
            <RequiredLabel>Full name</RequiredLabel>
            <input
              type="text"
              name="fullName"
              autoComplete="name"
              value={fullName}
              onChange={(event) => {
                setFullName(event.target.value)
                setFullNameError('')
              }}
              onBlur={() => setFullNameError(getFullNameError(fullName))}
              required
              aria-invalid={fullNameError ? true : undefined}
            />
            {fullNameError ? <span className="form-error">{fullNameError}</span> : null}
          </label>

          <label>
            <RequiredLabel>Email</RequiredLabel>
            <input
              type="email"
              name="email"
              autoComplete="username"
              value={email}
              onChange={(event) => {
                setEmail(event.target.value)
                setEmailError('')
              }}
              onBlur={() => setEmailError(getEmailError(email))}
              required
              aria-invalid={emailError ? true : undefined}
            />
            {emailError ? <span className="form-error">{emailError}</span> : null}
          </label>

          <label>
            <RequiredLabel>Mobile number</RequiredLabel>
            <input
              type="tel"
              name="mobileNumber"
              autoComplete="tel"
              inputMode="tel"
              value={mobileNumber}
              onChange={(event) => {
                const nextMobileNumber = sanitizeMobileNumber(event.target.value)
                setMobileNumber(nextMobileNumber)
                setMobileError(
                  nextMobileNumber && getMobileNumberError(nextMobileNumber)
                    ? getMobileNumberError(nextMobileNumber)
                    : '',
                )
              }}
              onBlur={() => setMobileError(getMobileNumberError(mobileNumber))}
              pattern="^\+?[0-9]{10,15}$"
              title="Enter a valid mobile number with 10 to 15 digits."
              maxLength={16}
              required
              aria-invalid={mobileError ? true : undefined}
            />
            {mobileError ? <span className="form-error">{mobileError}</span> : null}
          </label>

          <PasswordField
            label="Password"
            name="password"
            autoComplete="new-password"
            value={password}
            onChange={(value) => {
              setPassword(value)
              setPasswordError('')
            }}
            onBlur={() => setPasswordError(getPasswordError(password))}
            required
            minLength={8}
            pattern="(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^A-Za-z0-9]).{8,}"
            title="Password must be at least 8 characters and include uppercase, lowercase, a number, and a symbol."
            error={passwordError}
            hint="At least 8 characters, with uppercase, lowercase, a number, and a symbol."
          />

          <label>
            <RequiredLabel>I am a</RequiredLabel>
            <select
              value={role}
              onChange={(event) => setRole(event.target.value as RegisterRequest['role'])}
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
