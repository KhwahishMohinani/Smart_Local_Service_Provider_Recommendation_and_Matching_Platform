import { useState } from 'react'
import type { RegisterRequest } from '../api/authApi'

export const FULL_NAME_MAX_LENGTH = 150
export const MOBILE_NUMBER_MAX_LENGTH = 16
const PASSWORD_REQUIREMENTS = 'at least 8 characters, with uppercase, lowercase, a number, and a symbol'
export const PASSWORD_HINT = `${PASSWORD_REQUIREMENTS[0].toUpperCase()}${PASSWORD_REQUIREMENTS.slice(1)}.`

const MOBILE_NUMBER_PATTERN = /^\+?[0-9]{10,15}$/
const PASSWORD_PATTERN = /^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^A-Za-z0-9]).{8,}$/
const EMAIL_PATTERN = /^[^\s@]+@[^\s@]+\.[^\s@]+$/

export type RegisterField = 'fullName' | 'email' | 'mobileNumber' | 'password'
type RegisterValues = Record<RegisterField, string>
type RegisterErrors = Record<RegisterField, string>

export function validateFullName(value: string): string {
  if (!value.trim()) {
    return 'Full name is required.'
  }

  return value.trim().length > FULL_NAME_MAX_LENGTH
    ? `Full name must be ${FULL_NAME_MAX_LENGTH} characters or fewer.`
    : ''
}

export function validateEmail(value: string): string {
  if (!value.trim()) {
    return 'Email is required.'
  }

  return EMAIL_PATTERN.test(value.trim()) ? '' : 'Enter a valid email address.'
}

export function validatePassword(value: string): string {
  if (!value) {
    return 'Password is required.'
  }

  return PASSWORD_PATTERN.test(value) ? '' : `Password must be ${PASSWORD_REQUIREMENTS}.`
}

const validators: Record<RegisterField, (value: string) => string> = {
  fullName: validateFullName,
  email: validateEmail,
  mobileNumber(value) {
    if (!value.trim()) {
      return 'Mobile number is required.'
    }

    return MOBILE_NUMBER_PATTERN.test(value.trim()) ? '' : 'Enter a valid mobile number with 10 to 15 digits.'
  },
  password: validatePassword,
}

const emptyValues: RegisterValues = { fullName: '', email: '', mobileNumber: '', password: '' }

function sanitizeMobileNumber(value: string) {
  const hasLeadingPlus = value.trim().startsWith('+')
  const digits = value.replace(/\D/g, '').slice(0, 15)
  return hasLeadingPlus ? `+${digits}` : digits
}

export function useRegisterForm() {
  const [values, setValues] = useState<RegisterValues>(emptyValues)
  const [errors, setErrors] = useState<RegisterErrors>(emptyValues)
  const [role, setRole] = useState<RegisterRequest['role']>('Customer')

  function setField(field: RegisterField, rawValue: string) {
    const value = field === 'mobileNumber' ? sanitizeMobileNumber(rawValue) : rawValue
    setValues((current) => ({ ...current, [field]: value }))
    const liveError = field === 'mobileNumber' && value ? validators.mobileNumber(value) : ''
    setErrors((current) => ({ ...current, [field]: liveError }))
  }

  function validateField(field: RegisterField) {
    setErrors((current) => ({ ...current, [field]: validators[field](values[field]) }))
  }

  function validateAll(): boolean {
    const nextErrors: RegisterErrors = {
      fullName: validators.fullName(values.fullName),
      email: validators.email(values.email),
      mobileNumber: validators.mobileNumber(values.mobileNumber),
      password: validators.password(values.password),
    }
    setErrors(nextErrors)
    return Object.values(nextErrors).every((error) => !error)
  }

  function toRequest(): RegisterRequest {
    return {
      fullName: values.fullName.trim(),
      email: values.email.trim(),
      mobileNumber: values.mobileNumber.trim(),
      password: values.password,
      role,
    }
  }

  return { values, errors, role, setRole, setField, validateField, validateAll, toRequest }
}
