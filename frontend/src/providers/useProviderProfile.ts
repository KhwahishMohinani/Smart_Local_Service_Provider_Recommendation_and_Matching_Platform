import { useEffect, useState } from 'react'
import { EMPTY_POSTAL_ADDRESS, postalAddressesEqual, toPostalAddress } from '../address/postalAddress'
import { ApiError } from '../api/http'
import {
  acceptOwnRateCard,
  discardOwnProviderRevision,
  getOwnProviderProfile,
  submitOwnProviderProfile,
  updateOwnProviderProfile,
  type ProviderProfile,
  type UpdateProviderProfileRequest,
} from '../api/providerApi'
import { hasDraftRevision, toEditableProfile } from './providerReview'
import { toErrorMessage, type ActionRunner } from './useActionRunner'

const EMPTY_PROFILE: UpdateProviderProfileRequest = {
  businessName: '',
  description: '',
  address: EMPTY_POSTAL_ADDRESS,
  serviceRadiusKm: 10,
  isAvailable: true,
}

export function useProviderProfile(token: string, actions: ActionRunner) {
  const [profile, setProfile] = useState<ProviderProfile | null>(null)
  const [form, setForm] = useState<UpdateProviderProfileRequest>(EMPTY_PROFILE)
  const [isLoading, setIsLoading] = useState(true)
  const { setError, runAction } = actions

  useEffect(() => {
    let isMounted = true

    async function loadProfile() {
      try {
        const existingProfile = await getOwnProviderProfile(token)
        if (isMounted) {
          setProfile(existingProfile)
          setForm(toFormState(existingProfile))
        }
      } catch (loadError) {
        if (!isMounted) {
          return
        }

        if (loadError instanceof ApiError && loadError.status === 404) {
          setProfile(null)
          setForm(EMPTY_PROFILE)
        } else {
          setError(toErrorMessage(loadError, 'Unable to load provider profile.'))
        }
      } finally {
        if (isMounted) {
          setIsLoading(false)
        }
      }
    }

    void loadProfile()
    return () => {
      isMounted = false
    }
  }, [token, setError])

  const savedForm = profile ? toFormState(profile) : EMPTY_PROFILE
  const hasChanges =
    form.businessName.trim() !== savedForm.businessName ||
    form.description.trim() !== savedForm.description ||
    !postalAddressesEqual(form.address, savedForm.address) ||
    form.serviceRadiusKm !== savedForm.serviceRadiusKm ||
    form.isAvailable !== savedForm.isAvailable

  async function saveProfile(): Promise<ProviderProfile | null> {
    let savedProfile: ProviderProfile | null = null
    await runAction(async () => {
      const updatedProfile = await updateOwnProviderProfile(token, form)
      setProfile(updatedProfile)
      setForm(toFormState(updatedProfile))
      savedProfile = updatedProfile
      return 'Profile saved.'
    })
    return savedProfile
  }

  function acceptRateCard() {
    return runAction(async () => {
      const updatedProfile = await acceptOwnRateCard(token)
      setProfile(updatedProfile)
      if (updatedProfile.verificationStatus === 'Verified' && !hasDraftRevision(updatedProfile)) {
        return 'Rate card accepted.'
      }
      return 'Rate card accepted. You can submit for verification.'
    })
  }

  function submitVerification() {
    return runAction(async () => {
      const updatedProfile = await submitOwnProviderProfile(token)
      setProfile(updatedProfile)
      return updatedProfile.revision
        ? 'Changes submitted for admin review.'
        : 'Profile submitted for admin verification.'
    })
  }

  function discardRevision() {
    return runAction(async () => {
      const updatedProfile = await discardOwnProviderRevision(token)
      setProfile(updatedProfile)
      setForm(toFormState(updatedProfile))
      return 'Pending changes discarded.'
    })
  }

  async function reloadProfile(): Promise<ProviderProfile> {
    const latest = await getOwnProviderProfile(token)
    setProfile(latest)
    return latest
  }

  return {
    profile,
    editableProfile: profile ? toEditableProfile(profile) : null,
    setProfile,
    reloadProfile,
    form,
    setForm,
    hasChanges,
    isLoading,
    saveProfile,
    acceptRateCard,
    submitVerification,
    discardRevision,
  }
}

export type ProviderProfileState = ReturnType<typeof useProviderProfile>

function toFormState(liveProfile: ProviderProfile): UpdateProviderProfileRequest {
  const profile = toEditableProfile(liveProfile)
  return {
    businessName: profile.businessName,
    description: profile.description,
    address: toPostalAddress(profile.postalAddress),
    serviceRadiusKm: profile.serviceRadiusKm,
    isAvailable: profile.isAvailable,
  }
}
