import { useState, type FormEvent } from 'react'
import type { ProviderCategoryExperience, ProviderProfile } from '../api/providerApi'
import { toEditableProfile } from '../providers/providerReview'
import { hasCompleteIdentityProof, type ProfileSectionId } from '../providers/providerSetup'
import type { ServiceSelection } from '../providers/useServiceSelection'
import { formatInr } from '../shared/formatInr'
import { RequiredLabel } from './RequiredLabel'

interface ProviderServicesPanelProps {
  profile: ProviderProfile | null
  section: Extract<ProfileSectionId, 'services' | 'rate-card'>
  selection: ServiceSelection
  isSaving: boolean
  onAcceptRateCard: () => Promise<void>
}

export function ProviderServicesPanel({
  profile: liveProfile,
  section,
  selection,
  isSaving,
  onAcceptRateCard,
}: ProviderServicesPanelProps) {
  const { categories, catalogueServices, selectedCategoryId, selectedServiceIds, experienceYears } = selection

  async function handleAddServices(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    await selection.addServices()
  }

  function toggleService(serviceId: number) {
    if (selectedServiceIds.includes(serviceId)) {
      selection.setSelectedServiceIds(selectedServiceIds.filter((id) => id !== serviceId))
      return
    }

    selection.setSelectedServiceIds([...selectedServiceIds, serviceId])
  }

  if (!liveProfile) {
    return <p>Save your profile before adding services.</p>
  }

  const profile = toEditableProfile(liveProfile)
  if (!hasCompleteIdentityProof(profile)) {
    return <p>Save identity proof before adding services.</p>
  }

  const pendingServices = profile.revision?.services ?? []
  const allServices = [...profile.services, ...pendingServices]
  const offeredServiceIds = new Set(allServices.map((service) => service.serviceId))
  const keepsLastService =
    profile.services.length === 1 &&
    (profile.verificationStatus === 'Verified' || profile.verificationStatus === 'PendingVerification')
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
              onChange={(event) => selection.changeSelectedCategory(event.target.value)}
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
              onChange={(event) => selection.setExperienceYears(event.target.value)}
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
          <span className="status-pill">{allServices.length}</span>
        </div>
        {allServices.length === 0 ? <p>No services registered yet.</p> : null}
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
                onClick={() => void selection.removeService(service.id)}
                disabled={isSaving || keepsLastService}
                title={keepsLastService ? 'Keep at least one service on your profile.' : undefined}
              >
                Remove
              </button>
            </li>
          ))}
          {pendingServices.map((service) => (
            <li key={`pending-${service.serviceId}`}>
              <div>
                <strong>
                  {service.categoryName} · {service.serviceName}
                </strong>{' '}
                <span className="status-pill status-pill-pending">Not live yet</span>
                <p>
                  Customer price ₹{formatInr(service.customerPrice)} · Take-home ₹{formatInr(service.partnerTakeHome)}
                </p>
              </div>
              <button
                type="button"
                className="secondary-button"
                onClick={() => void selection.removePendingService(service.serviceId)}
                disabled={isSaving}
              >
                Remove
              </button>
            </li>
          ))}
        </ul>
        {keepsLastService ? <p className="field-hint">Keep at least one live service on your profile.</p> : null}
        {profile.categories.length > 0 ? (
          <ul className="experience-list">
            {profile.categories.map((category) => (
              <ExperienceItem
                key={`${category.categoryId}-${category.experienceYears}`}
                category={category}
                isSaving={isSaving}
                onSave={(years) => selection.updateExperience(category.categoryId, years)}
              />
            ))}
          </ul>
        ) : null}
      </section>
    )
  }

  if (section === 'rate-card') {
    const commissionPercent = allServices[0]?.commissionPercent

    return (
      <section className="profile-section">
        <h2>Your earnings and rate card</h2>
        <p className="field-hint">
          Customers pay the published price.{' '}
          {commissionPercent === undefined
            ? 'A platform commission is deducted from each job.'
            : `Platform commission is ${commissionPercent}%.`}
        </p>
        {allServices.length === 0 ? (
          <p>Add at least one service to preview your rate card.</p>
        ) : (
          <div className="rate-card-table-wrap">
            <table className="rate-card-table">
              <thead>
                <tr>
                  <th>Service</th>
                  <th>Customer price</th>
                  <th>Commission ({commissionPercent}%)</th>
                  <th>Take-home</th>
                </tr>
              </thead>
              <tbody>
                {allServices.map((service) => (
                  <tr key={service.serviceId}>
                    <td>
                      {service.categoryName} · {service.serviceName}
                    </td>
                    <td>₹{formatInr(service.customerPrice)}</td>
                    <td>-₹{formatInr(service.commissionAmount)}</td>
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

function ExperienceItem({
  category,
  isSaving,
  onSave,
}: {
  category: ProviderCategoryExperience
  isSaving: boolean
  onSave: (years: number) => Promise<boolean>
}) {
  const [draft, setDraft] = useState<string | null>(null)

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const years = Number(draft)
    if (years === category.experienceYears || (await onSave(years))) {
      setDraft(null)
    }
  }

  if (draft === null) {
    return (
      <li>
        <span>
          {category.categoryName}: {category.experienceYears} {category.experienceYears === 1 ? 'year' : 'years'}
        </span>
        <button
          type="button"
          className="text-button"
          aria-label={`Edit ${category.categoryName} experience`}
          disabled={isSaving}
          onClick={() => setDraft(String(category.experienceYears))}
        >
          Edit
        </button>
      </li>
    )
  }

  return (
    <li>
      <form className="experience-edit" onSubmit={handleSubmit}>
        <label>
          {category.categoryName} experience years
          <input
            type="number"
            min={0}
            step={1}
            value={draft}
            onChange={(event) => setDraft(event.target.value)}
            required
            autoFocus
          />
        </label>
        <div className="action-row">
          <button type="button" className="secondary-button" disabled={isSaving} onClick={() => setDraft(null)}>
            Cancel
          </button>
          <button type="submit" disabled={isSaving}>
            Save
          </button>
        </div>
      </form>
    </li>
  )
}
