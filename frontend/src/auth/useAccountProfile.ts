import { useCallback, useState } from 'react'
import { getAccountProfile, updateAccountProfile } from '../api/accountApi'
import { validateFullName } from '../pages/useRegisterForm'
import { toErrorMessage } from '../providers/useActionRunner'
import { useAsyncData } from '../shared/useAsyncData'
import { useAuth } from './useAuth'

export function useAccountProfile(pendingName: string | null = null) {
  const { token, updateFullName } = useAuth()
  const load = useCallback(() => getAccountProfile(token ?? ''), [token])
  const { data: profile, setData: setProfile, error: loadError, isLoading, reload } = useAsyncData(
    token ? load : null,
    'Your profile could not be loaded.',
  )
  const [draftName, setDraftName] = useState<string | null>(null)
  const [nameError, setNameError] = useState('')
  const [saveError, setSaveError] = useState('')
  const [statusMessage, setStatusMessage] = useState('')
  const [isSaving, setIsSaving] = useState(false)

  const savedName = pendingName ?? profile?.fullName ?? ''
  const fullName = draftName ?? savedName
  const hasChanges = profile !== null && fullName.trim() !== savedName

  function changeName(value: string) {
    setDraftName(value)
    setNameError('')
    setSaveError('')
    setStatusMessage('')
  }

  function resetName() {
    changeName(savedName)
    setDraftName(null)
  }

  function validateName() {
    setNameError(validateFullName(fullName))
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

    setSaveError('')
    setStatusMessage('')
    setIsSaving(true)

    try {
      const saved = await updateAccountProfile(token, fullName.trim())
      setProfile(saved)
      setDraftName(null)
      updateFullName(saved.fullName)
      setStatusMessage(
        saved.pendingNameReview
          ? 'Name change saved for review. Submit your pending profile changes when ready.'
          : 'Your name has been updated.',
      )
      return true
    } catch (submitError) {
      setSaveError(toErrorMessage(submitError, 'Your profile could not be saved.'))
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
    hasChanges,
    nameError,
    saveError,
    statusMessage,
    isSaving,
    changeName,
    resetName,
    validateName,
    save,
  }
}

export type AccountProfileState = ReturnType<typeof useAccountProfile>
