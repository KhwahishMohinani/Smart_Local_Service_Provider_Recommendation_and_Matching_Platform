import { useCallback, useState } from 'react'
import {
  isBlankPostalAddress,
  isCompletePostalAddress,
  postalAddressesEqual,
  toPostalAddress,
  type PostalAddress,
} from '../address/postalAddress'
import { getAccountProfile, updateAccountProfile } from '../api/accountApi'
import { validateFullName } from '../pages/useRegisterForm'
import { toErrorMessage } from '../providers/useActionRunner'
import { useAsyncData } from '../shared/useAsyncData'
import { useToast } from '../toast/useToast'
import { useAuth } from './useAuth'

export function useAccountProfile(pendingName: string | null = null, includeAddress = false) {
  const { token, updateFullName } = useAuth()
  const { showSuccess, showError } = useToast()
  const load = useCallback(() => getAccountProfile(token ?? ''), [token])
  const { data: profile, setData: setProfile, error: loadError, isLoading, reload } = useAsyncData(
    token ? load : null,
    'Your profile could not be loaded.',
  )
  const [draftName, setDraftName] = useState<string | null>(null)
  const [draftAddress, setDraftAddress] = useState<PostalAddress | null>(null)
  const [nameError, setNameError] = useState('')
  const [addressError, setAddressError] = useState('')
  const [isSaving, setIsSaving] = useState(false)

  const savedName = pendingName ?? profile?.fullName ?? ''
  const savedAddress = toPostalAddress(profile?.postalAddress)
  const fullName = draftName ?? savedName
  const address = draftAddress ?? savedAddress
  const hasNameChange = profile !== null && fullName.trim() !== savedName
  const hasAddressChange = includeAddress && profile !== null && !postalAddressesEqual(address, savedAddress)
  const hasChanges = hasNameChange || hasAddressChange

  function changeName(value: string) {
    setDraftName(value)
    setNameError('')
  }

  function changeAddress(value: PostalAddress) {
    setDraftAddress(value)
    setAddressError('')
  }

  function resetName() {
    changeName(savedName)
    setDraftName(null)
    setDraftAddress(null)
    setAddressError('')
  }

  function validateName() {
    setNameError(validateFullName(fullName))
  }

  function validateAddress() {
    if (!includeAddress || isBlankPostalAddress(address) || isCompletePostalAddress(address)) {
      setAddressError('')
      return ''
    }

    const error = 'Enter a complete address, or leave every address field empty.'
    setAddressError(error)
    return error
  }

  async function save(): Promise<boolean> {
    if (!token || !profile || isSaving) {
      return false
    }

    const validationError = validateFullName(fullName)
    if (validationError) {
      setNameError(validationError)
      return false
    }

    if (validateAddress()) {
      return false
    }

    setIsSaving(true)

    try {
      const saved = await updateAccountProfile(
        token,
        fullName.trim(),
        includeAddress ? address : undefined,
      )
      setProfile(saved)
      setDraftName(null)
      setDraftAddress(null)
      updateFullName(saved.fullName)
      showSuccess(
        saved.pendingNameReview
          ? 'Name change saved for review. Submit your pending profile changes when ready.'
          : includeAddress
            ? 'Your profile has been updated.'
            : 'Your name has been updated.',
      )
      return true
    } catch (submitError) {
      showError(toErrorMessage(submitError, 'Your profile could not be saved.'))
      return false
    } finally {
      setIsSaving(false)
    }
  }

  return {
    profile,
    loadError,
    isLoading,
    reload,
    fullName,
    address,
    hasChanges,
    nameError,
    addressError,
    isSaving,
    changeName,
    changeAddress,
    resetName,
    validateName,
    save,
  }
}

export type AccountProfileState = ReturnType<typeof useAccountProfile>
