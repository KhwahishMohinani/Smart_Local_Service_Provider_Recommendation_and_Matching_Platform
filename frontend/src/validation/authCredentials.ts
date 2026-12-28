const PASSWORD_REQUIREMENTS = 'at least 8 characters, with uppercase, lowercase, a number, and a symbol'
const PASSWORD_PATTERN = /^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^A-Za-z0-9]).{8,}$/
const EMAIL_PATTERN = /^[^\s@]+@[^\s@]+\.[^\s@]+$/

export const PASSWORD_HINT = `${PASSWORD_REQUIREMENTS[0].toUpperCase()}${PASSWORD_REQUIREMENTS.slice(1)}.`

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