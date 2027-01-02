import type { FormEvent, ReactNode } from 'react'
import { useAccountProfile, type AccountProfileState } from '../auth/useAccountProfile'
import { FULL_NAME_MAX_LENGTH } from '../pages/useRegisterForm'
import { AddressFields } from './AddressFields'
import { TextField } from './TextField'

interface AccountProfileFormProps {
  includeAddress?: boolean
}

export function AccountProfileForm({ includeAddress = false }: AccountProfileFormProps) {
  const account = useAccountProfile(null, includeAddress)

  return (
    <AccountProfileFields
      account={account}
      includeAddress={includeAddress}
      onSubmit={async () => {
        if (account.hasChanges) {
          await account.save()
        }
      }}
    >
      <div className="profile-editor-actions">
        {account.hasChanges ? (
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
  includeAddress?: boolean
  onSubmit: () => Promise<void>
  children?: ReactNode
}

export function AccountProfileFields({
  account,
  id,
  showHeading = false,
  includeAddress = false,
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

      {includeAddress ? (
        <section className="profile-section">
          <h2>Saved address</h2>
          <AddressFields
            value={account.address}
            hint="Save the address you use most often. You can reuse it when you request a service. Leave these fields empty if you do not want a saved address."
            requiredFields={false}
            onChange={account.changeAddress}
          />
          {account.addressError ? <p className="form-error" role="alert">{account.addressError}</p> : null}
        </section>
      ) : null}

      {children}
    </form>
  )
}
