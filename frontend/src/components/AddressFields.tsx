import { INDIAN_STATES, type PostalAddress } from '../address/postalAddress'
import { RequiredLabel } from './RequiredLabel'

interface AddressFieldsProps {
  value: PostalAddress
  onChange: (value: PostalAddress) => void
  previousAddress?: string
  hint: string
  disabled?: boolean
  requiredFields?: boolean
}

export function AddressFields({
  value,
  onChange,
  previousAddress,
  hint,
  disabled = false,
  requiredFields = true,
}: AddressFieldsProps) {
  function update<K extends keyof PostalAddress>(field: K, fieldValue: PostalAddress[K]) {
    onChange({ ...value, [field]: fieldValue, country: 'India' })
  }

  const showPreviousAddress =
    Boolean(previousAddress?.trim()) &&
    !value.state.trim() &&
    !value.city.trim() &&
    !value.area.trim() &&
    !value.building.trim()

  function FieldLabel({ children }: { children: string }) {
    return requiredFields ? <RequiredLabel>{children}</RequiredLabel> : children
  }

  return (
    <div className="address-fields">
      <p className="field-hint">{hint}</p>
      {showPreviousAddress ? (
        <p className="field-hint">Current saved address: {previousAddress}. Fill in the fields below to update it.</p>
      ) : null}

      <div className="form-grid">
        <label>
          <FieldLabel>Country</FieldLabel>
          <input value="India" readOnly disabled />
        </label>
        <label>
          <FieldLabel>State</FieldLabel>
          <select
            value={value.state}
            onChange={(event) => update('state', event.target.value)}
            required={requiredFields}
            disabled={disabled}
          >
            <option value="">Choose a state</option>
            {INDIAN_STATES.map((state) => (
              <option key={state} value={state}>
                {state}
              </option>
            ))}
          </select>
        </label>
      </div>

      <div className="form-grid">
        <label>
          <FieldLabel>City</FieldLabel>
          <input
            value={value.city}
            onChange={(event) => update('city', event.target.value)}
            placeholder="e.g. Jodhpur"
            required={requiredFields}
            disabled={disabled}
          />
        </label>
        <label>
          <FieldLabel>PIN code</FieldLabel>
          <input
            value={value.pinCode}
            onChange={(event) => update('pinCode', event.target.value.replace(/\D/g, '').slice(0, 6))}
            placeholder="e.g. 342001"
            inputMode="numeric"
            maxLength={6}
            required={requiredFields}
            disabled={disabled}
          />
        </label>
      </div>

      <label>
        <FieldLabel>Area / locality</FieldLabel>
        <input
          value={value.area}
          onChange={(event) => update('area', event.target.value)}
          placeholder="e.g. Sardarpura"
          required={requiredFields}
          disabled={disabled}
        />
      </label>
      <label>
        Road / street
        <input
          value={value.road}
          onChange={(event) => update('road', event.target.value)}
          placeholder="e.g. 5th Avenue"
          disabled={disabled}
        />
      </label>
      <label>
        <FieldLabel>Building / house / shop</FieldLabel>
        <input
          value={value.building}
          onChange={(event) => update('building', event.target.value)}
          placeholder="e.g. 12, Shanti Apartments"
          required={requiredFields}
          disabled={disabled}
        />
      </label>
      <label>
        Landmark
        <input
          value={value.landmark}
          onChange={(event) => update('landmark', event.target.value)}
          placeholder="e.g. Clock tower"
          disabled={disabled}
        />
      </label>
    </div>
  )
}
