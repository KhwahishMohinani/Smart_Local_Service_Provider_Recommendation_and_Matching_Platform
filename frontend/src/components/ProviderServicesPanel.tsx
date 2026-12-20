import type { FormEvent } from 'react'
import type { CatalogueService, ServiceCategory } from '../api/catalogueApi'
import type { ProviderProfile } from '../api/providerApi'
import type { ProfileSectionId } from '../providers/providerSetup'
import { RequiredLabel } from './RequiredLabel'

interface ProviderServicesPanelProps {
  profile: ProviderProfile | null
  section: Extract<ProfileSectionId, 'services' | 'rate-card'>
  categories: ServiceCategory[]
  catalogueServices: CatalogueService[]
  selectedCategoryId: string
  selectedServiceIds: number[]
  experienceYears: string
  isSaving: boolean
  onSelectedCategoryIdChange: (categoryId: string) => void
  onSelectedServiceIdsChange: (serviceIds: number[]) => void
  onExperienceYearsChange: (experienceYears: string) => void
  onAddServices: () => Promise<void>
  onRemoveService: (offeredServiceId: number) => Promise<void>
  onAcceptRateCard: () => Promise<void>
}

export function ProviderServicesPanel({
  profile,
  section,
  categories,
  catalogueServices,
  selectedCategoryId,
  selectedServiceIds,
  experienceYears,
  isSaving,
  onSelectedCategoryIdChange,
  onSelectedServiceIdsChange,
  onExperienceYearsChange,
  onAddServices,
  onRemoveService,
  onAcceptRateCard,
}: ProviderServicesPanelProps) {
  async function handleAddServices(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    await onAddServices()
  }

  function toggleService(serviceId: number) {
    if (selectedServiceIds.includes(serviceId)) {
      onSelectedServiceIdsChange(selectedServiceIds.filter((id) => id !== serviceId))
      return
    }

    onSelectedServiceIdsChange([...selectedServiceIds, serviceId])
  }

  if (!profile) {
    return <p>Save your profile before adding services.</p>
  }

  if (!profile.identityDocumentType || !profile.identityDocumentNumber || !profile.identityDocumentFileName) {
    return <p>Save identity proof before adding services.</p>
  }

  const offeredServiceIds = new Set(profile.services.map((service) => service.serviceId))
  const availableSubcategories = catalogueServices.filter(
    (service) =>
      String(service.categoryId) === selectedCategoryId &&
      !offeredServiceIds.has(service.id) &&
      service.customerPrice > 0,
  )
  const rateCardAccepted = Boolean(profile.rateCardAcceptedAtUtc)

  if (section === 'services') {
    return (
      <section className="profile-section">
        <h2>Services</h2>
        <p className="field-hint">
          Choose a category, enter your experience in that trade, and select the jobs you can do. Prices are set by admin.
        </p>
        <form className="stack-form" onSubmit={handleAddServices}>
          <label>
            <RequiredLabel>Category</RequiredLabel>
            <select
              value={selectedCategoryId}
              onChange={(event) => onSelectedCategoryIdChange(event.target.value)}
              required
            >
              {categories.map((category) => (
                <option key={category.id} value={category.id}>
                  {category.name}
                </option>
              ))}
            </select>
          </label>

          <label>
            <RequiredLabel>Experience years</RequiredLabel>
            <input
              type="number"
              min={0}
              value={experienceYears}
              onChange={(event) => onExperienceYearsChange(event.target.value)}
              placeholder="e.g. 5"
              required
            />
            <span className="field-hint">Years of experience in this category.</span>
          </label>

          <fieldset className="subcategory-fieldset">
            <legend>
              <RequiredLabel>Subcategory</RequiredLabel>
            </legend>
            {availableSubcategories.length === 0 ? (
              <p className="field-hint">No priced subcategories are available in this category.</p>
            ) : (
              <div className="subcategory-list">
                {availableSubcategories.map((service) => (
                  <label key={service.id} className="checkbox-row subcategory-option">
                    <input
                      type="checkbox"
                      checked={selectedServiceIds.includes(service.id)}
                      onChange={() => toggleService(service.id)}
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

          <button
            type="submit"
            disabled={isSaving || selectedServiceIds.length === 0 || availableSubcategories.length === 0}
          >
            {selectedServiceIds.length > 1 ? 'Add services' : 'Add service'}
          </button>
        </form>

        <div className="section-heading registered-services-heading">
          <h3>Your services</h3>
          <span className="status-pill">{profile.services.length}</span>
        </div>
        {profile.services.length === 0 ? <p>No services registered yet.</p> : null}
        <ul className="item-list">
          {profile.services.map((service) => (
            <li key={service.id}>
              <div>
                <strong>
                  {service.categoryName} · {service.serviceName}
                </strong>
                <p>
                  Customer price ₹{formatInr(service.customerPrice)} · Take-home ₹{formatInr(service.partnerTakeHome)}
                </p>
              </div>
              <button
                type="button"
                className="secondary-button"
                onClick={() => void onRemoveService(service.id)}
                disabled={isSaving}
              >
                Remove
              </button>
            </li>
          ))}
        </ul>
        {profile.categories.length > 0 ? (
          <ul className="experience-list">
            {profile.categories.map((category) => (
              <li key={category.categoryId}>
                {category.categoryName}: {category.experienceYears} years
              </li>
            ))}
          </ul>
        ) : null}
      </section>
    )
  }

  if (section === 'rate-card') {
    return (
      <section className="profile-section">
        <h2>Your earnings and rate card</h2>
        <p className="field-hint">
          Customers pay the published price. Platform commission is 20%. Kit deduction applies only when a service uses a standard kit.
        </p>
        {profile.services.length === 0 ? (
          <p>Add at least one service to preview your rate card.</p>
        ) : (
          <div className="rate-card-table-wrap">
            <table className="rate-card-table">
              <thead>
                <tr>
                  <th>Service</th>
                  <th>Customer price</th>
                  <th>Commission (20%)</th>
                  <th>Kit deduction</th>
                  <th>Take-home</th>
                </tr>
              </thead>
              <tbody>
                {profile.services.map((service) => (
                  <tr key={service.id}>
                    <td>
                      {service.categoryName} · {service.serviceName}
                    </td>
                    <td>₹{formatInr(service.customerPrice)}</td>
                    <td>-₹{formatInr(service.commissionAmount)}</td>
                    <td>-₹{formatInr(service.kitDeduction)}</td>
                    <td>₹{formatInr(service.partnerTakeHome)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}

        <p className="status-pill">
          {rateCardAccepted ? 'Rate card accepted' : 'Rate card not accepted yet'}
        </p>
        <label className="checkbox-row">
          <input
            type="checkbox"
            checked={rateCardAccepted}
            disabled={isSaving || profile.services.length === 0 || rateCardAccepted}
            onChange={(event) => {
              if (event.target.checked) {
                void onAcceptRateCard()
              }
            }}
          />
          <span>I understand and accept the rate card</span>
        </label>
      </section>
    )
  }

  return null
}

function formatInr(amount: number): string {
  return amount.toLocaleString('en-IN', { minimumFractionDigits: 0, maximumFractionDigits: 2 })
}
