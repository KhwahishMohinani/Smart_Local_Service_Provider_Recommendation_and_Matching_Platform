import type { FormEvent, ReactNode } from 'react'
import { useAccountProfile, type AccountProfileState } from '../auth/useAccountProfile'
import { FULL_NAME_MAX_LENGTH } from '../pages/useRegisterForm'
import { TextField } from './TextField'

export function AccountProfileForm() {
  const account = useAccountProfile()

  return (
    <AccountProfileFields
      account={account}
      onSubmit={async () => {
        if (account.hasChanges) {
          await account.save()
        }
      }}
    >
      {account.statusMessage ? <p className="status-message" role="status">{account.statusMessage}</p> : null}

      <div className="profile-editor-actions">
        {account.profile && account.fullName !== account.profile.fullName ? (
          <button type="button" className="secondary-button" disabled={account.isSaving} onClick={account.resetName}>
            Reset
          </button>
        ) : null}
        <button type="submit" disabled={!account.hasChanges || account.isSaving}>
          {account.isSaving ? 'Saving...' : 'Save'}
        </button>
      </div>
    </AccountProfileFields>
  )
}

interface AccountProfileFieldsProps {
  account: AccountProfileState
  id?: string
  showHeading?: boolean
  onSubmit: () => Promise<void>
  children?: ReactNode
}

export function AccountProfileFields({
  account,
  id,
  showHeading = false,
  onSubmit,
  children,
}: AccountProfileFieldsProps) {
  const { profile } = account

  if (account.isLoading) {
    return <p>Loading your profile...</p>
  }

  if (!profile) {
    return (
      <div className="account-profile-load-error">
        <p className="form-error" role="alert">{account.loadError || 'Your profile could not be loaded.'}</p>
        <button type="button" className="secondary-button" onClick={() => void account.reload()}>
          Try again
        </button>
      </div>
    )
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    await onSubmit()
  }

  return (
    <form id={id} className="stack-form account-profile-form" onSubmit={handleSubmit} noValidate>
      <section className="profile-section">
        {showHeading ? <h2>Personal details</h2> : null}
        <TextField
          label="Name"
          name="fullName"
          autoComplete="name"
          value={account.fullName}
          onChange={account.changeName}
          onBlur={account.validateName}
          maxLength={FULL_NAME_MAX_LENGTH}
          required
          error={account.nameError}
        />
        <label>
          Email
          <input
            type="email"
            name="email"
            value={profile.email}
            readOnly
            aria-describedby="account-profile-locked-hint"
          />
        </label>
        <label>
          Mobile number
          <input
            type="tel"
            name="mobileNumber"
            value={profile.mobileNumber || 'Not provided'}
            readOnly
            aria-describedby="account-profile-locked-hint"
          />
        </label>
        <p id="account-profile-locked-hint" className="field-hint">
          Email and mobile number can't be changed.
        </p>
      </section>

      {account.saveError ? <p className="form-error" role="alert">{account.saveError}</p> : null}
      {children}
    </form>
  )
}
