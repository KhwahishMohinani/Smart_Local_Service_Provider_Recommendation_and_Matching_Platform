import { useEffect, useState } from 'react'
import {
  getCatalogueCategories,
  getCatalogueServices,
  type CatalogueService,
  type ServiceCategory,
} from '../api/catalogueApi'
import {
  addOwnProviderServices,
  removeOwnPendingService,
  removeOwnProviderService,
  updateOwnProviderExperience,
  type ProviderProfile,
} from '../api/providerApi'
import { hasDraftRevision, hasPendingRevision, isApprovedCategory, toEditableProfile } from './providerReview'
import { toErrorMessage, type ActionRunner } from './useActionRunner'
import type { ReviewConfirmation } from './useReviewConfirmation'

export function useServiceSelection(
  token: string,
  liveProfile: ProviderProfile | null,
  setProfile: (profile: ProviderProfile) => void,
  actions: ActionRunner,
  review: ReviewConfirmation,
) {
  const profile = liveProfile ? toEditableProfile(liveProfile) : null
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

  async function confirmServiceChange(): Promise<boolean> {
    if (!liveProfile) {
      return true
    }

    const needsReview =
      liveProfile.verificationStatus === 'PendingVerification' ||
      hasPendingRevision(liveProfile) ||
      liveProfile.verificationStatus === 'Verified'
    if (!needsReview) {
      return true
    }

    return review.confirmReview(liveProfile)
  }

  async function addServices() {
    const years = Number(experienceYears)
    const categoryId = Number(selectedCategoryId)
    const approved = liveProfile?.categories.find((category) => category.categoryId === categoryId)
    const needsReview =
      liveProfile?.verificationStatus !== 'Verified' ||
      hasPendingRevision(liveProfile) ||
      !isApprovedCategory(liveProfile, categoryId) ||
      approved?.experienceYears !== years
    if (needsReview && !(await review.confirmReview(liveProfile))) {
      return false
    }

    return runAction(async () => {
      const savedProfile = await addOwnProviderServices(token, {
        serviceIds: selectedServiceIds,
        experienceYears: years,
      })
      setProfile(savedProfile)
      setSelectedServiceIds([])
      const added = selectedServiceIds.length > 1 ? 'Services added.' : 'Service added.'
      return hasDraftRevision(savedProfile)
        ? `${added} Accept the rate card and submit your changes for review.`
        : `${added} Review and accept the rate card.`
    })
  }

  async function removeService(offeredServiceId: number) {
    if (!(await confirmServiceChange())) {
      return false
    }

    return runAction(async () => {
      setProfile(await removeOwnProviderService(token, offeredServiceId))
      return 'Service removed.'
    })
  }

  async function removePendingService(serviceId: number) {
    if (!(await confirmServiceChange())) {
      return false
    }

    return runAction(async () => {
      setProfile(await removeOwnPendingService(token, serviceId))
      return 'Service removed.'
    })
  }

  async function updateExperience(categoryId: number, years: number) {
    const approved = liveProfile?.categories.find((category) => category.categoryId === categoryId)
    const revertsToApproved = liveProfile?.verificationStatus === 'Verified' && approved?.experienceYears === years
    const needsReview =
      hasPendingRevision(liveProfile) ||
      liveProfile?.verificationStatus !== 'Verified' ||
      !revertsToApproved
    if (needsReview && !(await review.confirmReview(liveProfile))) {
      return false
    }

    return runAction(async () => {
      setProfile(await updateOwnProviderExperience(token, categoryId, years))
      return 'Experience updated.'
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
    removePendingService,
    updateExperience,
  }
}

export type ServiceSelection = ReturnType<typeof useServiceSelection>

function experienceForCategory(profile: ProviderProfile | null, categoryId: number): string {
  const experience = profile?.categories.find((category) => category.categoryId === categoryId)
  return String(experience?.experienceYears ?? 0)
}
