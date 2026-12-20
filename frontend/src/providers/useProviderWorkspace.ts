import { useEffect, useState } from 'react'
import {
  getCatalogueCategories,
  getCatalogueServices,
  type CatalogueService,
  type ServiceCategory,
} from '../api/catalogueApi'
import { ApiError } from '../api/http'
import {
  acceptOwnRateCard,
  addOwnProviderServices,
  getOwnProviderProfile,
  removeOwnProviderService,
  downloadOwnIdentityDocument,
  submitOwnProviderProfile,
  updateOwnProviderIdentity,
  updateOwnProviderProfile,
  type ProviderProfile,
  type UpdateProviderProfileRequest,
} from '../api/providerApi'

const EMPTY_PROFILE: UpdateProviderProfileRequest = {
  businessName: '',
  description: '',
  address: '',
  serviceRadiusKm: 10,
  isAvailable: true,
}

export function useProviderWorkspace(token: string) {
  const [profile, setProfile] = useState<ProviderProfile | null>(null)
  const [form, setForm] = useState<UpdateProviderProfileRequest>(EMPTY_PROFILE)
  const [categories, setCategories] = useState<ServiceCategory[]>([])
  const [catalogueServices, setCatalogueServices] = useState<CatalogueService[]>([])
  const [selectedCategoryId, setSelectedCategoryId] = useState('')
  const [selectedServiceIds, setSelectedServiceIds] = useState<number[]>([])
  const [experienceYears, setExperienceYears] = useState('0')
  const [identityDocumentType, setIdentityDocumentType] = useState('')
  const [identityDocumentNumber, setIdentityDocumentNumber] = useState('')
  const [identityDocumentFile, setIdentityDocumentFile] = useState<File | null>(null)
  const [error, setError] = useState('')
  const [statusMessage, setStatusMessage] = useState('')
  const [isLoading, setIsLoading] = useState(true)
  const [isSaving, setIsSaving] = useState(false)

  useEffect(() => {
    let isMounted = true

    async function loadProviderWorkspace() {
      try {
        const [loadedCategories, services] = await Promise.all([
          getCatalogueCategories(token),
          getCatalogueServices(token),
        ])
        if (!isMounted) {
          return
        }

        setCategories(loadedCategories)
        setCatalogueServices(services)
        if (loadedCategories[0]) {
          setSelectedCategoryId(String(loadedCategories[0].id))
        }

        try {
          const existingProfile = await getOwnProviderProfile(token)
          if (!isMounted) {
            return
          }

          setProfile(existingProfile)
          setForm(toFormState(existingProfile))
          setIdentityDocumentType(existingProfile.identityDocumentType ?? '')
          setIdentityDocumentNumber(existingProfile.identityDocumentNumber ?? '')
          if (loadedCategories[0]) {
            setExperienceYears(experienceForCategory(existingProfile, loadedCategories[0].id))
          }
        } catch (profileError) {
          if (profileError instanceof ApiError && profileError.status === 404) {
            setProfile(null)
            setForm(EMPTY_PROFILE)
            setIdentityDocumentType('')
            setIdentityDocumentNumber('')
            setIdentityDocumentFile(null)
            return
          }

          throw profileError
        }
      } catch (loadError) {
        if (isMounted) {
          setError(loadError instanceof Error ? loadError.message : 'Unable to load provider profile.')
        }
      } finally {
        if (isMounted) {
          setIsLoading(false)
        }
      }
    }

    void loadProviderWorkspace()
    return () => {
      isMounted = false
    }
  }, [token])

  function changeSelectedCategory(categoryId: string) {
    setSelectedCategoryId(categoryId)
    setSelectedServiceIds([])
    setExperienceYears(experienceForCategory(profile, Number(categoryId)))
  }

  async function saveProfile() {
    return runAction(async () => {
      const savedProfile = await updateOwnProviderProfile(token, form)
      setProfile(savedProfile)
      setForm(toFormState(savedProfile))
      setStatusMessage('Profile saved. Add identity proof next.')
    })
  }

  async function saveIdentity() {
    return runAction(async () => {
      const savedProfile = await updateOwnProviderIdentity(token, {
        documentType: identityDocumentType,
        documentNumber: identityDocumentNumber,
        file: identityDocumentFile,
      })
      setProfile(savedProfile)
      setIdentityDocumentType(savedProfile.identityDocumentType ?? '')
      setIdentityDocumentNumber(savedProfile.identityDocumentNumber ?? '')
      setIdentityDocumentFile(null)
      setStatusMessage('Identity proof saved. You can add your services next.')
    })
  }

  async function viewIdentityDocument() {
    setError('')
    try {
      const document = await downloadOwnIdentityDocument(token)
      openDocument(document.blob)
    } catch (viewError) {
      setError(viewError instanceof Error ? viewError.message : 'Unable to open the identity document.')
    }
  }

  async function addServices() {
    return runAction(async () => {
      const savedProfile = await addOwnProviderServices(token, {
        serviceIds: selectedServiceIds,
        experienceYears: Number(experienceYears),
      })
      setProfile(savedProfile)
      setSelectedServiceIds([])
      setStatusMessage(
        selectedServiceIds.length > 1
          ? 'Services added. Review and accept the rate card.'
          : 'Service added. Review and accept the rate card.',
      )
    })
  }

  async function removeService(offeredServiceId: number) {
    return runAction(async () => {
      const savedProfile = await removeOwnProviderService(token, offeredServiceId)
      setProfile(savedProfile)
      setExperienceYears(experienceForCategory(savedProfile, Number(selectedCategoryId)))
      setStatusMessage('Service removed. Accept the updated rate card before submitting.')
    })
  }

  async function acceptRateCard() {
    return runAction(async () => {
      const savedProfile = await acceptOwnRateCard(token)
      setProfile(savedProfile)
      setStatusMessage('Rate card accepted. You can submit for verification.')
    })
  }

  async function submitVerification() {
    return runAction(async () => {
      const savedProfile = await submitOwnProviderProfile(token)
      setProfile(savedProfile)
      setStatusMessage('Profile submitted for admin verification.')
    })
  }

  function clearMessages() {
    setError('')
    setStatusMessage('')
  }

  async function runAction(action: () => Promise<void>) {
    setError('')
    setStatusMessage('')
    setIsSaving(true)

    try {
      await action()
      return true
    } catch (actionError) {
      setError(actionError instanceof Error ? actionError.message : 'The request could not be completed.')
      return false
    } finally {
      setIsSaving(false)
    }
  }

  return {
    profile,
    form,
    setForm,
    categories,
    catalogueServices,
    selectedCategoryId,
    selectedServiceIds,
    setSelectedServiceIds,
    changeSelectedCategory,
    experienceYears,
    setExperienceYears,
    identityDocumentType,
    setIdentityDocumentType,
    identityDocumentNumber,
    setIdentityDocumentNumber,
    identityDocumentFile,
    setIdentityDocumentFile,
    error,
    statusMessage,
    isLoading,
    isSaving,
    saveProfile,
    saveIdentity,
    viewIdentityDocument,
    addServices,
    removeService,
    acceptRateCard,
    submitVerification,
    clearMessages,
  }
}

export type ProviderWorkspace = ReturnType<typeof useProviderWorkspace>

function toFormState(profile: ProviderProfile): UpdateProviderProfileRequest {
  return {
    businessName: profile.businessName,
    description: profile.description,
    address: profile.address,
    serviceRadiusKm: profile.serviceRadiusKm,
    isAvailable: profile.isAvailable,
  }
}

function experienceForCategory(profile: ProviderProfile | null, categoryId: number): string {
  const experience = profile?.categories.find((category) => category.categoryId === categoryId)
  return String(experience?.experienceYears ?? 0)
}

function openDocument(blob: Blob) {
  const url = URL.createObjectURL(blob)
  const link = window.document.createElement('a')
  link.href = url
  link.target = '_blank'
  link.rel = 'noopener noreferrer'
  link.click()
}
