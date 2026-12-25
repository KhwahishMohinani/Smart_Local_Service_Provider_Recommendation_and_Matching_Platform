import type { CatalogueService, ServiceCategory } from '../api/catalogueApi'
import { formatInr } from '../shared/formatInr'
import { RequiredLabel } from './RequiredLabel'

interface ServicePickerProps {
  categories: ServiceCategory[]
  services: CatalogueService[]
  categoryId: string
  serviceId: string
  onCategoryChange: (categoryId: string) => void
  onServiceChange: (serviceId: string) => void
}

export function ServicePicker({
  categories,
  services,
  categoryId,
  serviceId,
  onCategoryChange,
  onServiceChange,
}: ServicePickerProps) {
  return (
    <>
      <label>
        <RequiredLabel>Category</RequiredLabel>
        <select value={categoryId} onChange={(event) => onCategoryChange(event.target.value)} required>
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
        {services.length === 0 ? (
          <p className="field-hint">No services are available in this category.</p>
        ) : (
          <div className="subcategory-list">
            {services.map((service) => (
              <label key={service.id} className="checkbox-row subcategory-option">
                <input
                  type="radio"
                  name="serviceId"
                  checked={serviceId === String(service.id)}
                  onChange={() => onServiceChange(String(service.id))}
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
    </>
  )
}
