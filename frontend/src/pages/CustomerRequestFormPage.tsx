import { useEffect, useMemo, useState, type FormEvent } from 'react'
import { Link, useNavigate, useParams, useSearchParams } from 'react-router-dom'
import { getCatalogueCategories, getCatalogueServices, type CatalogueService, type ServiceCategory } from '../api/catalogueApi'
import {
  createServiceRequest,
  getOwnServiceRequest,
  updateServiceRequest,
  type SaveServiceRequest,
} from '../api/serviceRequestApi'
import { useAuth } from '../auth/useAuth'
import { RequiredLabel } from '../components/RequiredLabel'
import { formatInr, isChangeableRequest, toTimeInputValue } from '../customers/formatServiceRequest'

const MAX_BOOKING_DAYS_AHEAD = 4

const HOUR_OPTIONS = Array.from({ length: 24 }, (_, hour) => `${String(hour).padStart(2, '0')}:00`)

function toHourOption(time: string): string {
  return HOUR_OPTIONS.includes(time) ? time : ''
}

interface RequestFormState {
  categoryId: string
  serviceId: string
  description: string
  address: string
  preferredDate: string
  preferredTime: string
  budget: string
}

const emptyRequestForm: RequestFormState = {
  categoryId: '',
  serviceId: '',
  description: '',
  address: '',
  preferredDate: '',
  preferredTime: '',
  budget: '',
}

export function CustomerRequestFormPage() {
  const { token } = useAuth()
  const navigate = useNavigate()
  const { requestId } = useParams()
  const [searchParams] = useSearchParams()
  const isEdit = requestId !== undefined
  const parsedRequestId = Number(requestId)
  const copyFromId = Number(searchParams.get('copyFrom'))
  const isCopy = !isEdit && Number.isInteger(copyFromId) && copyFromId > 0
  const [categories, setCategories] = useState<ServiceCategory[]>([])
  const [catalogueServices, setCatalogueServices] = useState<CatalogueService[]>([])
  const [requestForm, setRequestForm] = useState<RequestFormState>(emptyRequestForm)
  const [error, setError] = useState('')
  const [isLoading, setIsLoading] = useState(true)
  const [isSaving, setIsSaving] = useState(false)
  const [isUnavailable, setIsUnavailable] = useState(false)

  const categoryServices = useMemo(
    () =>
      catalogueServices.filter(
        (service) => String(service.categoryId) === requestForm.categoryId && service.customerPrice > 0,
      ),
    [catalogueServices, requestForm.categoryId],
  )

  useEffect(() => {
    if (!token) {
      return
    }

    let isMounted = true

    async function loadFormData() {
      if (!token) {
        return
      }

      if (isEdit && (!Number.isInteger(parsedRequestId) || parsedRequestId <= 0)) {
        setIsUnavailable(true)
        setError('The service request was not found.')
        setIsLoading(false)
        return
      }

      try {
        const [loadedCategories, loadedServices, existingRequest, sourceRequest] = await Promise.all([
          getCatalogueCategories(token),
          getCatalogueServices(token),
          isEdit ? getOwnServiceRequest(token, parsedRequestId) : Promise.resolve(null),
          isCopy ? getOwnServiceRequest(token, copyFromId).catch(() => null) : Promise.resolve(null),
        ])

        if (!isMounted) {
          return
        }

        setCategories(loadedCategories)
        setCatalogueServices(loadedServices)

        if (existingRequest) {
          if (!isChangeableRequest(existingRequest.status)) {
            setIsUnavailable(true)
            setError('This request can no longer be edited.')
            return
          }

          setRequestForm({
            categoryId: String(existingRequest.categoryId),
            serviceId: String(existingRequest.serviceId),
            description: existingRequest.description,
            address: existingRequest.address,
            preferredDate: existingRequest.preferredDate,
            preferredTime: toHourOption(toTimeInputValue(existingRequest.preferredTime)),
            budget: existingRequest.budget === null ? '' : String(existingRequest.budget),
          })
          return
        }

        if (sourceRequest) {
          setRequestForm({
            categoryId: String(sourceRequest.categoryId),
            serviceId: String(sourceRequest.serviceId),
            description: sourceRequest.description,
            address: sourceRequest.address,
            preferredDate: tomorrowDateValue(),
            preferredTime: '',
            budget: sourceRequest.budget === null ? '' : String(sourceRequest.budget),
          })
          return
        }

        const firstCategoryId = String(loadedCategories[0]?.id ?? '')
        const firstServiceId = String(
          loadedServices.find((service) => String(service.categoryId) === firstCategoryId)?.id ?? '',
        )
        setRequestForm({
          ...emptyRequestForm,
          categoryId: firstCategoryId,
          serviceId: firstServiceId,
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

    void loadFormData()
    return () => {
      isMounted = false
    }
  }, [copyFromId, isCopy, isEdit, parsedRequestId, token])

  if (!token) {
    return null
  }

  function handleCategoryChange(categoryId: string) {
    const firstServiceId = String(
      catalogueServices.find((service) => String(service.categoryId) === categoryId)?.id ?? '',
    )
    setRequestForm((current) => ({ ...current, categoryId, serviceId: firstServiceId }))
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (!token) {
      return
    }

    setError('')
    setIsSaving(true)

    try {
      const request = toSaveRequest(requestForm)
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

  if (isLoading) {
    return (
      <section className="workspace-card">
        <p>Loading request form...</p>
      </section>
    )
  }

  if (isUnavailable) {
    return (
      <div className="workspace-page">
        <section className="workspace-card">
          <p className="form-error" role="alert">{error || 'The service request was not found.'}</p>
          <Link className="secondary-link" to="/requests">
            Back to my requests
          </Link>
        </section>
      </div>
    )
  }

  return (
    <div className="workspace-page">
      <section className="workspace-hero">
        <div>
          <p className="eyebrow">Customer</p>
          <h1>{isEdit ? 'Edit request' : 'Request a service'}</h1>
          <p>Choose the job, describe the problem, and tell us where and when you need help.</p>
        </div>
      </section>

      <section className="workspace-card">
        <Link className="secondary-link" to={isEdit ? '/requests' : '/dashboard'}>
          {isEdit ? 'Back to my requests' : 'Back to dashboard'}
        </Link>

        {categories.length === 0 ? (
          <p className="field-hint">No catalogue services are available yet.</p>
        ) : (
          <form className="stack-form" onSubmit={handleSubmit}>
            <label>
              <RequiredLabel>Category</RequiredLabel>
              <select
                value={requestForm.categoryId}
                onChange={(event) => handleCategoryChange(event.target.value)}
                required
              >
                {categories.map((category) => (
                  <option key={category.id} value={category.id}>
                    {category.name}
                  </option>
                ))}
              </select>
            </label>

            <fieldset className="subcategory-fieldset">
              <legend>
                <RequiredLabel>Service</RequiredLabel>
              </legend>
              {categoryServices.length === 0 ? (
                <p className="field-hint">No services are available in this category.</p>
              ) : (
                <div className="subcategory-list">
                  {categoryServices.map((service) => (
                    <label key={service.id} className="checkbox-row subcategory-option">
                      <input
                        type="radio"
                        name="serviceId"
                        checked={requestForm.serviceId === String(service.id)}
                        onChange={() => setRequestForm((current) => ({ ...current, serviceId: String(service.id) }))}
                        required
                      />
                      <span>
                        {service.name}
                        <span className="field-hint">{service.description}</span>
                      </span>
                      <strong className="service-price">₹{formatInr(service.customerPrice)}</strong>
                    </label>
                  ))}
                </div>
              )}
            </fieldset>

            <label>
              <RequiredLabel>Problem</RequiredLabel>
              <textarea
                value={requestForm.description}
                onChange={(event) => setRequestForm((current) => ({ ...current, description: event.target.value }))}
                placeholder="e.g. AC is running but not cooling"
                required
              />
            </label>

            <label>
              <RequiredLabel>Service address</RequiredLabel>
              <input
                value={requestForm.address}
                onChange={(event) => setRequestForm((current) => ({ ...current, address: event.target.value }))}
                placeholder="Area, city"
                required
              />
              <span className="field-hint">We use this address to find nearby providers later.</span>
            </label>

            <div className="form-grid">
              <label>
                <RequiredLabel>Preferred date</RequiredLabel>
                <input
                  type="date"
                  min={todayDateValue()}
                  max={lastBookableDateValue()}
                  value={requestForm.preferredDate}
                  onChange={(event) =>
                    setRequestForm((current) => ({ ...current, preferredDate: event.target.value }))
                  }
                  required
                />
              </label>
              <label>
                <RequiredLabel>Preferred time</RequiredLabel>
                <select
                  value={requestForm.preferredTime}
                  onChange={(event) =>
                    setRequestForm((current) => ({ ...current, preferredTime: event.target.value }))
                  }
                  required
                >
                  <option value="">Choose a time</option>
                  {HOUR_OPTIONS.map((value) => (
                    <option key={value} value={value}>
                      {value}
                    </option>
                  ))}
                </select>
              </label>
            </div>
            <span className="field-hint">
              Each booking is a one-hour slot. You can book up to {MAX_BOOKING_DAYS_AHEAD} days ahead; choose a slot at
              least 2 hours 15 minutes from now so a provider has time to confirm.
            </span>

            <label>
              Budget (INR, optional)
              <input
                type="number"
                min={1}
                step="0.01"
                value={requestForm.budget}
                onChange={(event) => setRequestForm((current) => ({ ...current, budget: event.target.value }))}
                placeholder="e.g. 1000"
              />
            </label>

            <div className="action-row">
              <button type="submit" disabled={isSaving || categoryServices.length === 0 || !requestForm.serviceId}>
                {isSaving ? 'Saving...' : isEdit ? 'Save request' : 'Submit request'}
              </button>
              <button
                type="button"
                className="secondary-button"
                disabled={isSaving}
                onClick={() => navigate(isEdit ? '/requests' : '/dashboard')}
              >
                Cancel
              </button>
            </div>
          </form>
        )}

        {error ? <p className="form-error" role="alert">{error}</p> : null}
      </section>
    </div>
  )
}

function toSaveRequest(form: RequestFormState): SaveServiceRequest {
  return {
    serviceId: Number(form.serviceId),
    description: form.description,
    address: form.address,
    preferredDate: form.preferredDate,
    preferredTime: form.preferredTime,
    budget: form.budget.trim() === '' ? null : Number(form.budget),
  }
}

function todayDateValue(): string {
  return toDateInputValue(new Date())
}

function lastBookableDateValue(): string {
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
