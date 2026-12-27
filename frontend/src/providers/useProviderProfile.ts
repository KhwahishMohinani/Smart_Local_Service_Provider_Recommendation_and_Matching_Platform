import { useEffect, useState } from 'react'
import { ApiError } from '../api/http'
import {
  acceptOwnRateCard,
  getOwnProviderProfile,
  submitOwnProviderProfile,
  updateOwnProviderProfile,
  type ProviderProfile,
  type UpdateProviderProfileRequest,
} from '../api/providerApi'
import { toErrorMessage, type ActionRunner } from './useActionRunner'

const EMPTY_PROFILE: UpdateProviderProfileRequest = {
  businessName: '',
  description: '',
  address: '',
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

  function saveProfile() {
    return runAction(async () => {
      const savedProfile = await updateOwnProviderProfile(token, form)
      setProfile(savedProfile)
      setForm(toFormState(savedProfile))
      return 'Profile saved. Add identity proof next.'
    })
  }

  function acceptRateCard() {
    return runAction(async () => {
      setProfile(await acceptOwnRateCard(token))
      return 'Rate card accepted. You can submit for verification.'
    })
  }

  function submitVerification() {
    return runAction(async () => {
      setProfile(await submitOwnProviderProfile(token))
      return 'Profile submitted for admin verification.'
    })
  }

  return { profile, setProfile, form, setForm, isLoading, saveProfile, acceptRateCard, submitVerification }
}

export type ProviderProfileState = ReturnType<typeof useProviderProfile>

function toFormState(profile: ProviderProfile): UpdateProviderProfileRequest {
  return {
    businessName: profile.businessName,
    description: profile.description,
    address: profile.address,
    serviceRadiusKm: profile.serviceRadiusKm,
    isAvailable: profile.isAvailable,
  }
}
