import { useEffect, useState, type FormEvent } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import {
  createCatalogueService,
  getAdminCatalogueCategories,
  getAdminCatalogueServices,
  updateCatalogueService,
  type CatalogueServiceRequest,
  type ServiceCategory,
} from '../api/catalogueApi'
import { useAuth } from '../auth/useAuth'
import { RequiredLabel } from '../components/RequiredLabel'

const emptyServiceForm = {
  categoryId: '',
  name: '',
  description: '',
  customerPrice: '',
  kitDeduction: '0',
}

export function AdminCatalogueServiceFormPage() {
  const { token } = useAuth()
  const navigate = useNavigate()
  const { serviceId } = useParams()
  const isEdit = serviceId !== undefined
  const parsedServiceId = Number(serviceId)
  const [categories, setCategories] = useState<ServiceCategory[]>([])
  const [serviceForm, setServiceForm] = useState(emptyServiceForm)
  const [error, setError] = useState('')
  const [isLoading, setIsLoading] = useState(true)
  const [isSaving, setIsSaving] = useState(false)
  const [isMissingService, setIsMissingService] = useState(false)

  const activeCategories = categories.filter((category) => category.isActive)

  useEffect(() => {
    if (!token) {
      return
    }

    let isMounted = true

    async function loadFormData() {
      if (!token) {
        return
      }

      if (isEdit && (!Number.isInteger(parsedServiceId) || parsedServiceId <= 0)) {
        setIsMissingService(true)
        setError('The catalogue service was not found.')
        setIsLoading(false)
        return
      }

      try {
        const [loadedCategories, loadedServices] = await Promise.all([
          getAdminCatalogueCategories(token),
          isEdit ? getAdminCatalogueServices(token) : Promise.resolve([]),
        ])

        if (!isMounted) {
          return
        }

        const nextActiveCategories = loadedCategories.filter((category) => category.isActive)
        setCategories(loadedCategories)

        if (isEdit) {
          const service = loadedServices.find((item) => item.id === parsedServiceId && item.isActive)
          if (!service) {
            setIsMissingService(true)
            setError('The catalogue service was not found.')
            return
          }

          setServiceForm({
            categoryId: String(service.categoryId),
            name: service.name,
            description: service.description,
            customerPrice: String(service.customerPrice),
            kitDeduction: String(service.kitDeduction),
          })
          return
        }

        setServiceForm({
          ...emptyServiceForm,
          categoryId: String(nextActiveCategories[0]?.id ?? ''),
        })
      } catch (loadError) {
        if (isMounted) {
          setError(loadError instanceof Error ? loadError.message : 'Unable to load the service catalogue.')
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
  }, [isEdit, parsedServiceId, token])

  if (!token) {
    return null
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (!token) {
      return
    }

    setError('')
    setIsSaving(true)

    try {
      const request = toServiceRequest(serviceForm)
      if (isEdit) {
        await updateCatalogueService(token, parsedServiceId, request)
        navigate('/catalogue', { state: { statusMessage: 'Service updated.' } })
      } else {
        await createCatalogueService(token, request)
        navigate('/catalogue', { state: { statusMessage: 'Service added to the catalogue.' } })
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
        <p>Loading services...</p>
      </section>
    )
  }

  if (isMissingService || (Boolean(error) && categories.length === 0)) {
    return (
      <div className="workspace-page">
        <section className="workspace-card">
          <p className="form-error" role="alert">{error || 'The catalogue service was not found.'}</p>
          <Link className="secondary-link" to="/catalogue">
            Back to services
          </Link>
        </section>
      </div>
    )
  }

  return (
    <div className="workspace-page">
      <section className="workspace-hero">
        <div>
          <p className="eyebrow">Admin</p>
          <h1>{isEdit ? 'Edit service' : 'Add service'}</h1>
          <p>
            {isEdit
              ? 'Update the published job, price, and kit deduction providers can offer.'
              : 'Publish a catalogue job with the customer price providers will offer.'}
          </p>
        </div>
      </section>

      <section className="workspace-card">
        <Link className="secondary-link" to="/catalogue">
          Back to services
        </Link>

        {activeCategories.length === 0 ? (
          <>
            <p className="field-hint">Add a category before publishing a service.</p>
            <Link className="secondary-link" to="/catalogue/categories/Create">
              Add category
            </Link>
          </>
        ) : (
          <form className="stack-form" onSubmit={handleSubmit}>
            <label>
              <RequiredLabel>Category</RequiredLabel>
              <select
                value={serviceForm.categoryId}
                onChange={(event) => setServiceForm((current) => ({ ...current, categoryId: event.target.value }))}
                required
              >
                {activeCategories.map((category) => (
                  <option key={category.id} value={category.id}>
                    {category.name}
                  </option>
                ))}
              </select>
            </label>
            <label>
              <RequiredLabel>Service name</RequiredLabel>
              <input
                value={serviceForm.name}
                onChange={(event) => setServiceForm((current) => ({ ...current, name: event.target.value }))}
                required
              />
            </label>
            <label>
              Description
              <input
                value={serviceForm.description}
                onChange={(event) => setServiceForm((current) => ({ ...current, description: event.target.value }))}
              />
            </label>
            <label>
              <RequiredLabel>Customer price (INR)</RequiredLabel>
              <input
                type="number"
                min={1}
                step="0.01"
                value={serviceForm.customerPrice}
                onChange={(event) => setServiceForm((current) => ({ ...current, customerPrice: event.target.value }))}
                required
              />
            </label>
            <label>
              Kit deduction (INR)
              <input
                type="number"
                min={0}
                step="0.01"
                value={serviceForm.kitDeduction}
                onChange={(event) => setServiceForm((current) => ({ ...current, kitDeduction: event.target.value }))}
              />
            </label>
            <div className="action-row">
              <button type="submit" disabled={isSaving || activeCategories.length === 0}>
                {isSaving ? 'Saving...' : isEdit ? 'Save service' : 'Add service'}
              </button>
              <button
                type="button"
                className="secondary-button"
                disabled={isSaving}
                onClick={() => navigate('/catalogue')}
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

function toServiceRequest(form: typeof emptyServiceForm): CatalogueServiceRequest {
  return {
    categoryId: Number(form.categoryId),
    name: form.name,
    description: form.description,
    customerPrice: Number(form.customerPrice),
    kitDeduction: Number(form.kitDeduction),
  }
}
