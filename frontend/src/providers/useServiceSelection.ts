import { useEffect, useState } from 'react'
import {
  getCatalogueCategories,
  getCatalogueServices,
  type CatalogueService,
  type ServiceCategory,
} from '../api/catalogueApi'
import {
  addOwnProviderServices,
  removeOwnProviderService,
  type ProviderProfile,
} from '../api/providerApi'
import { toErrorMessage, type ActionRunner } from './useActionRunner'

export function useServiceSelection(
  token: string,
  profile: ProviderProfile | null,
  setProfile: (profile: ProviderProfile) => void,
  actions: ActionRunner,
) {
  const [categories, setCategories] = useState<ServiceCategory[]>([])
  const [catalogueServices, setCatalogueServices] = useState<CatalogueService[]>([])
  const [selectedCategoryId, setSelectedCategoryId] = useState('')
  const [selectedServiceIds, setSelectedServiceIds] = useState<number[]>([])
  const savedExperienceYears = experienceForCategory(profile, Number(selectedCategoryId))
  const [experienceYears, setExperienceYears] = useState(savedExperienceYears)
  const [syncedExperienceYears, setSyncedExperienceYears] = useState(savedExperienceYears)
  const [isLoading, setIsLoading] = useState(true)
  const { setError, runAction } = actions

  if (syncedExperienceYears !== savedExperienceYears) {
    setSyncedExperienceYears(savedExperienceYears)
    setExperienceYears(savedExperienceYears)
  }

  useEffect(() => {
    let isMounted = true

    async function loadCatalogue() {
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
      } catch (loadError) {
        if (isMounted) {
          setError(toErrorMessage(loadError, 'Unable to load the service catalogue.'))
        }
      } finally {
        if (isMounted) {
          setIsLoading(false)
        }
      }
    }

    void loadCatalogue()
    return () => {
      isMounted = false
    }
  }, [token, setError])

  function changeSelectedCategory(categoryId: string) {
    setSelectedCategoryId(categoryId)
    setSelectedServiceIds([])
    setExperienceYears(experienceForCategory(profile, Number(categoryId)))
  }

  function addServices() {
    return runAction(async () => {
      const savedProfile = await addOwnProviderServices(token, {
        serviceIds: selectedServiceIds,
        experienceYears: Number(experienceYears),
      })
      setProfile(savedProfile)
      setSelectedServiceIds([])
      return selectedServiceIds.length > 1
        ? 'Services added. Review and accept the rate card.'
        : 'Service added. Review and accept the rate card.'
    })
  }

  function removeService(offeredServiceId: number) {
    return runAction(async () => {
      setProfile(await removeOwnProviderService(token, offeredServiceId))
      return 'Service removed. Accept the updated rate card before submitting.'
    })
  }

  return {
    categories,
    catalogueServices,
    selectedCategoryId,
    changeSelectedCategory,
    selectedServiceIds,
    setSelectedServiceIds,
    experienceYears,
    setExperienceYears,
    isLoading,
    addServices,
    removeService,
  }
}

export type ServiceSelection = ReturnType<typeof useServiceSelection>

function experienceForCategory(profile: ProviderProfile | null, categoryId: number): string {
  const experience = profile?.categories.find((category) => category.categoryId === categoryId)
  return String(experience?.experienceYears ?? 0)
}
