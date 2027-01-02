import { useEffect, useMemo, useState, type FormEvent } from 'react'
import {
  EMPTY_POSTAL_ADDRESS,
  isCompletePostalAddress,
  toPostalAddress,
  type PostalAddress,
} from '../address/postalAddress'
import { useNavigate, useSearchParams } from 'react-router-dom'
import { getAccountProfile } from '../api/accountApi'
import {
  getCatalogueCategories,
  getCatalogueServices,
  type CatalogueService,
  type ServiceCategory,
} from '../api/catalogueApi'
import {
  createServiceRequest,
  getOwnServiceRequest,
  updateServiceRequest,
  type SaveServiceRequest,
} from '../api/serviceRequestApi'
import { MAX_BOOKING_DAYS_AHEAD } from '../shared/matchingRules'
import { isChangeableRequest, toTimeInputValue } from './formatServiceRequest'
import { UNPAID_JOB_MESSAGE } from './unpaidJob'
import { useHasUnpaidCompletedBooking } from './useHasUnpaidCompletedBooking'

export const HOUR_OPTIONS = Array.from({ length: 24 }, (_, hour) => `${String(hour).padStart(2, '0')}:00`)

function toHourOption(time: string): string {
  return HOUR_OPTIONS.includes(time) ? time : ''
}

export interface RequestFormState {
  categoryId: string
  serviceId: string
  description: string
  address: PostalAddress
  preferredDate: string
  preferredTime: string
}

const emptyRequestForm: RequestFormState = {
  categoryId: '',
  serviceId: '',
  description: '',
  address: EMPTY_POSTAL_ADDRESS,
  preferredDate: '',
  preferredTime: '',
}

function servicesInCategory(services: CatalogueService[], categoryId: string): CatalogueService[] {
  return services.filter((service) => String(service.categoryId) === categoryId)
}

function initialCategoryId(categories: ServiceCategory[], requestedCategoryId: string | null): string {
  const category = categories.find((candidate) => String(candidate.id) === requestedCategoryId) ?? categories[0]
  return String(category?.id ?? '')
}

function firstServiceIdInCategory(services: CatalogueService[], categoryId: string): string {
  return String(servicesInCategory(services, categoryId)[0]?.id ?? '')
}

/**
 * Loads the catalogue (and the request being edited) and owns the form state.
 * Mount it with a distinct `key` per request so state never leaks between routes.
 */
export function useRequestForm(token: string | null, requestId: string | undefined) {
  const navigate = useNavigate()
  const isEdit = requestId !== undefined
  const parsedRequestId = Number(requestId)
  const [searchParams] = useSearchParams()
  const copyFromId = Number(searchParams.get('copyFrom'))
  const isCopy = !isEdit && Number.isInteger(copyFromId) && copyFromId > 0
  const requestedCategoryId = searchParams.get('categoryId')
  const [categories, setCategories] = useState<ServiceCategory[]>([])
  const [catalogueServices, setCatalogueServices] = useState<CatalogueService[]>([])
  const [requestForm, setRequestForm] = useState<RequestFormState>(emptyRequestForm)
  const [error, setError] = useState('')
  const [isLoading, setIsLoading] = useState(true)
  const [isSaving, setIsSaving] = useState(false)
  const [isUnavailable, setIsUnavailable] = useState(false)
  const [savedAddress, setSavedAddress] = useState('')
  const [profileAddress, setProfileAddress] = useState<PostalAddress>(EMPTY_POSTAL_ADDRESS)
  const [useProfileAddress, setUseProfileAddress] = useState(false)
  const hasUnpaidCompletedJob = useHasUnpaidCompletedBooking()
  const hasUnpaidJob = !isEdit && hasUnpaidCompletedJob
  const hasProfileAddress = isCompletePostalAddress(profileAddress)

  const categoryServices = useMemo(
    () => servicesInCategory(catalogueServices, requestForm.categoryId),
    [catalogueServices, requestForm.categoryId],
  )

  useEffect(() => {
    if (!token) {
      return
    }

    let isMounted = true

    async function loadFormData(authToken: string) {
      if (isEdit && (!Number.isInteger(parsedRequestId) || parsedRequestId <= 0)) {
        setIsUnavailable(true)
        setError('The service request was not found.')
        setIsLoading(false)
        return
      }

      try {
        const [loadedCategories, loadedServices, existingRequest, sourceRequest, accountProfile] = await Promise.all([
          getCatalogueCategories(authToken),
          getCatalogueServices(authToken),
          isEdit ? getOwnServiceRequest(authToken, parsedRequestId) : Promise.resolve(null),
          isCopy ? getOwnServiceRequest(authToken, copyFromId).catch(() => null) : Promise.resolve(null),
          getAccountProfile(authToken).catch(() => null),
        ])

        if (!isMounted) {
          return
        }

        setCategories(loadedCategories)
        setCatalogueServices(loadedServices)

        const loadedProfileAddress = toPostalAddress(accountProfile?.postalAddress)
        const canUseProfileAddress = isCompletePostalAddress(loadedProfileAddress)
        setProfileAddress(loadedProfileAddress)

        if (existingRequest) {
          if (!isChangeableRequest(existingRequest.status)) {
            setIsUnavailable(true)
            setError('This request can no longer be edited.')
            return
          }

          setSavedAddress(existingRequest.address)
          setUseProfileAddress(false)
          setRequestForm({
            categoryId: String(existingRequest.categoryId),
            serviceId: String(existingRequest.serviceId),
            description: existingRequest.description,
            address: toPostalAddress(existingRequest.postalAddress),
            preferredDate: existingRequest.preferredDate,
            preferredTime: toHourOption(toTimeInputValue(existingRequest.preferredTime)),
          })
          return
        }

        if (sourceRequest) {
          setSavedAddress(sourceRequest.address)
          setUseProfileAddress(false)
          setRequestForm({
            categoryId: String(sourceRequest.categoryId),
            serviceId: String(sourceRequest.serviceId),
            description: sourceRequest.description,
            address: toPostalAddress(sourceRequest.postalAddress),
            preferredDate: tomorrowDateValue(),
            preferredTime: '',
          })
          return
        }

        if (isCopy) {
          setError('We could not copy your earlier request.')
        }

        const categoryId = initialCategoryId(loadedCategories, requestedCategoryId)
        setUseProfileAddress(canUseProfileAddress)
        setRequestForm({
          ...emptyRequestForm,
          categoryId,
          serviceId: firstServiceIdInCategory(loadedServices, categoryId),
          address: canUseProfileAddress ? loadedProfileAddress : EMPTY_POSTAL_ADDRESS,
          preferredDate: tomorrowDateValue(),
        })
      } catch (loadError) {
        if (isMounted) {
          setIsUnavailable(true)
          setError(loadError instanceof Error ? loadError.message : 'Unable to load the request form.')
        }
      } finally {
        if (isMounted) {
          setIsLoading(false)
        }
      }
    }

    void loadFormData(token)
    return () => {
      isMounted = false
    }
  }, [copyFromId, isCopy, isEdit, parsedRequestId, requestedCategoryId, token])

  function updateField<K extends keyof RequestFormState>(field: K, value: RequestFormState[K]) {
    setRequestForm((current) => ({ ...current, [field]: value }))
  }

  function selectCategory(categoryId: string) {
    setRequestForm((current) => ({
      ...current,
      categoryId,
      serviceId: firstServiceIdInCategory(catalogueServices, categoryId),
    }))
  }

  function toggleProfileAddress(checked: boolean) {
    setUseProfileAddress(checked)
    setRequestForm((current) => ({
      ...current,
      address: checked && hasProfileAddress ? profileAddress : current.address,
    }))
  }

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (!token) {
      return
    }

    setError('')
    if (!isEdit && hasUnpaidJob) {
      setError(UNPAID_JOB_MESSAGE)
      return
    }

    setIsSaving(true)

    try {
      const request = toSaveRequest({
        ...requestForm,
        address: useProfileAddress && hasProfileAddress ? profileAddress : requestForm.address,
      })
      if (isEdit) {
        await updateServiceRequest(token, parsedRequestId, request)
        navigate(`/requests/${parsedRequestId}`, { state: { statusMessage: 'Request updated.', wasRematched: true } })
      } else {
        const created = await createServiceRequest(token, request)
        navigate(`/requests/${created.id}`, { state: { statusMessage: 'Request submitted.' } })
      }
    } catch (submitError) {
      setError(submitError instanceof Error ? submitError.message : 'The request could not be completed.')
    } finally {
      setIsSaving(false)
    }
  }

  return {
    isEdit,
    categories,
    categoryServices,
    requestForm,
    error,
    isLoading,
    isSaving,
    isUnavailable,
    hasUnpaidJob,
    savedAddress,
    profileAddress,
    hasProfileAddress,
    useProfileAddress,
    updateField,
    selectCategory,
    toggleProfileAddress,
    submit,
  }
}

function toSaveRequest(form: RequestFormState): SaveServiceRequest {
  return {
    serviceId: Number(form.serviceId),
    description: form.description,
    address: form.address,
    preferredDate: form.preferredDate,
    preferredTime: form.preferredTime,
  }
}

export function todayDateValue(): string {
  return toDateInputValue(new Date())
}

export function lastBookableDateValue(): string {
  const lastDay = new Date()
  lastDay.setDate(lastDay.getDate() + MAX_BOOKING_DAYS_AHEAD)
  return toDateInputValue(lastDay)
}

function tomorrowDateValue(): string {
  const tomorrow = new Date()
  tomorrow.setDate(tomorrow.getDate() + 1)
  return toDateInputValue(tomorrow)
}

function toDateInputValue(date: Date): string {
  const year = date.getFullYear()
  const month = String(date.getMonth() + 1).padStart(2, '0')
  const day = String(date.getDate()).padStart(2, '0')
  return `${year}-${month}-${day}`
}
