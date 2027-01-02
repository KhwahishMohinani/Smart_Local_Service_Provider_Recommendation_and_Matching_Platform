import type { FormEvent } from 'react'
import type { UpdateProviderProfileRequest } from '../api/providerApi'
import { SERVICE_RADIUS_MAX_KM } from '../providers/providerReview'
import type { ProfileSectionId } from '../providers/providerSetup'
import { AddressFields } from './AddressFields'
import { RequiredLabel } from './RequiredLabel'

interface ProviderProfileFormProps {
  form: UpdateProviderProfileRequest
  previousAddress?: string
  section: Extract<ProfileSectionId, 'business' | 'location'>
  onChange: (form: UpdateProviderProfileRequest) => void
  onSubmit: () => Promise<void>
}

export function ProviderProfileForm({
  form,
  previousAddress,
  section,
  onChange,
  onSubmit,
}: ProviderProfileFormProps) {
  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    await onSubmit()
  }

  return (
    <form id="provider-profile-form" className="stack-form" onSubmit={handleSubmit}>
      {section === 'business' ? (
        <section className="profile-section">
          <h2>Business details</h2>
          <p className="field-hint">These details appear on your public listing for customers.</p>
          <label>
            <RequiredLabel>Business name</RequiredLabel>
            <input
              value={form.businessName}
              onChange={(event) => onChange({ ...form, businessName: event.target.value })}
              placeholder="e.g. CoolAir Services"
              required
            />
            <span className="field-hint">Shown to customers as your listing name. A shop name or your own name both work.</span>
          </label>
          <label>
            <RequiredLabel>Description</RequiredLabel>
            <textarea
              value={form.description}
              onChange={(event) => onChange({ ...form, description: event.target.value })}
              placeholder="e.g. AC repair and installation for homes"
              required
            />
            <span className="field-hint">Tell customers what you do, who you serve, and the area you cover.</span>
          </label>
        </section>
      ) : (
        <section className="profile-section">
          <h2>Location and availability</h2>
          <AddressFields
            value={form.address}
            previousAddress={previousAddress}
            hint="We use this address to place you on the map for nearby matching. Area, road, and PIN code help us find the right locality."
            onChange={(address) => onChange({ ...form, address })}
          />
          <label>
            <RequiredLabel>Service radius (km)</RequiredLabel>
            <input
              type="number"
              min={1}
              max={SERVICE_RADIUS_MAX_KM}
              step="0.1"
              value={form.serviceRadiusKm}
              onChange={(event) => onChange({ ...form, serviceRadiusKm: Number(event.target.value) })}
              placeholder="e.g. 10"
              required
            />
            <span className="field-hint">Up to {SERVICE_RADIUS_MAX_KM} km.</span>
          </label>
          <label className="checkbox-row">
            <input
              type="checkbox"
              checked={form.isAvailable}
              onChange={(event) => onChange({ ...form, isAvailable: event.target.checked })}
            />
            <span>
              Available for new work
              <span className="field-hint">Turn this off to pause new customer requests.</span>
            </span>
          </label>
        </section>
      )}
    </form>
  )
}
