import { useEffect, useMemo, useState } from 'react'
import { useLocation, useNavigate } from 'react-router-dom'
import {
  deleteCatalogueService,
  getAdminCatalogueCategories,
  getAdminCatalogueServices,
  type CatalogueService,
  type ServiceCategory,
} from '../api/catalogueApi'
import { formatInr } from '../shared/formatInr'
import { DataTable, type DataTableColumn } from './DataTable'
import { FilteredDataTable } from './filters/FilteredDataTable'
import type { RowFilter } from './filters/tableFilters'

interface AdminCataloguePanelProps {
  token: string
}

interface AdminCatalogueData {
  categories: ServiceCategory[]
  services: CatalogueService[]
}

interface CatalogueLocationState {
  statusMessage?: string
}

export function AdminCataloguePanel({ token }: AdminCataloguePanelProps) {
  const navigate = useNavigate()
  const location = useLocation()
  const [categories, setCategories] = useState<ServiceCategory[]>([])
  const [services, setServices] = useState<CatalogueService[]>([])
  const [error, setError] = useState('')
  const [statusMessage, setStatusMessage] = useState(
    (location.state as CatalogueLocationState | null)?.statusMessage ?? '',
  )
  const [isLoading, setIsLoading] = useState(true)
  const [isSaving, setIsSaving] = useState(false)

  const activeCategories = categories.filter((category) => category.isActive)
  const activeServices = services.filter((service) => service.isActive)
  const serviceFilters = useMemo<RowFilter<CatalogueService>[]>(
    () => [
      { key: 'service', label: 'Service', type: 'text', getValue: (service) => service.name },
      {
        key: 'category',
        label: 'Category',
        type: 'select',
        options: categories
          .filter((category) => category.isActive)
          .map((category) => ({ value: String(category.id), label: category.name })),
        getValue: (service) => String(service.categoryId),
      },
    ],
    [categories],
  )

  function applyCatalogue(catalogue: AdminCatalogueData) {
    setCategories(catalogue.categories)
    setServices(catalogue.services)
  }

  useEffect(() => {
    let isMounted = true

    async function loadInitialCatalogue() {
      try {
        const catalogue = await fetchAdminCatalogue(token)
        if (!isMounted) {
          return
        }

        applyCatalogue(catalogue)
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

    void loadInitialCatalogue()
    return () => {
      isMounted = false
    }
  }, [token])

  async function handleDeleteService(service: CatalogueService) {
    const shouldDelete = window.confirm(`Delete ${service.name}? Providers will no longer be able to offer it.`)
    if (!shouldDelete) {
      return
    }

    setError('')
    setStatusMessage('')
    setIsSaving(true)

    try {
      await deleteCatalogueService(token, service.id)
      applyCatalogue(await fetchAdminCatalogue(token))
      setStatusMessage('Service deleted.')
    } catch (actionError) {
      setError(actionError instanceof Error ? actionError.message : 'The request could not be completed.')
    } finally {
      setIsSaving(false)
    }
  }

  const serviceColumns: DataTableColumn<CatalogueService>[] = [
    { key: 'name', header: 'Service', render: (service) => service.name },
    { key: 'category', header: 'Category', render: (service) => service.categoryName },
    {
      key: 'description',
      header: 'Description',
      render: (service) => service.description || '—',
    },
    {
      key: 'price',
      header: 'Customer price',
      align: 'right',
      render: (service) => `₹${formatInr(service.customerPrice)}`,
    },
    {
      key: 'takeHome',
      header: 'Take-home',
      align: 'right',
      render: (service) => `₹${formatInr(service.partnerTakeHome)}`,
    },
  ]

  const categoryColumns: DataTableColumn<ServiceCategory>[] = [
    { key: 'name', header: 'Category', render: (category) => category.name },
    {
      key: 'description',
      header: 'Description',
      render: (category) => category.description || '—',
    },
    {
      key: 'services',
      header: 'Services',
      align: 'right',
      render: (category) =>
        String(activeServices.filter((service) => service.categoryId === category.id).length),
    },
  ]

  if (isLoading) {
    return (
      <section className="workspace-card">
        <p>Loading services...</p>
      </section>
    )
  }

  return (
    <>
      <section className="workspace-card">
        <div className="section-heading">
          <h2>Catalogue services</h2>
          <button
            type="button"
            disabled={isSaving || activeCategories.length === 0}
            onClick={() => navigate('/catalogue/services/Create')}
          >
            Add service
          </button>
        </div>
        {activeCategories.length === 0 ? (
          <p className="field-hint">Add a category before publishing a service.</p>
        ) : null}

        <FilteredDataTable
          filters={serviceFilters}
          columns={serviceColumns}
          rows={activeServices}
          getRowId={(service) => service.id}
          emptyMessage="No services have been added yet."
          actionsLabel={(service) => `Actions for ${service.name}`}
          getRowActions={(service) => [
            { id: 'edit', label: 'Edit', onSelect: () => navigate(`/catalogue/services/${service.id}/edit`) },
            { id: 'delete', label: 'Delete', tone: 'danger', onSelect: () => void handleDeleteService(service) },
          ]}
        />
      </section>

      <section className="workspace-card">
        <div className="section-heading">
          <h2>Categories</h2>
          <button
            type="button"
            className="secondary-button"
            disabled={isSaving}
            onClick={() => navigate('/catalogue/categories/Create')}
          >
            Add category
          </button>
        </div>

        <DataTable
          columns={categoryColumns}
          rows={activeCategories}
          getRowId={(category) => category.id}
          emptyMessage="No categories have been added yet."
        />
      </section>

      {error ? <p className="form-error" role="alert">{error}</p> : null}
      {statusMessage ? <p className="status-message">{statusMessage}</p> : null}
    </>
  )
}

async function fetchAdminCatalogue(token: string): Promise<AdminCatalogueData> {
  const [categories, services] = await Promise.all([
    getAdminCatalogueCategories(token),
    getAdminCatalogueServices(token),
  ])

  return { categories, services }
}
