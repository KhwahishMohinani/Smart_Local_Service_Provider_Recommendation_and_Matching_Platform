import { Link, useLocation, useNavigate, useParams } from 'react-router-dom'
import { formatPostalAddress } from '../address/postalAddress'
import { useAuth } from '../auth/useAuth'
import { getRequestFormOrigin } from '../customers/requestFormOrigin'
import { UNPAID_JOB_MESSAGE } from '../customers/unpaidJob'
import { AddressFields } from '../components/AddressFields'
import { RequiredLabel } from '../components/RequiredLabel'
import { ServicePicker } from '../components/ServicePicker'
import {
  HOUR_OPTIONS,
  lastBookableDateValue,
  todayDateValue,
  useRequestForm,
} from '../customers/useRequestForm'
import { formatDuration, MAX_BOOKING_DAYS_AHEAD, MINIMUM_LEAD_MINUTES } from '../shared/matchingRules'

export function CustomerRequestFormPage() {
  const { requestId } = useParams()

  // A distinct key per route/request gives each one fresh state (no stale error screen when navigating).
  return <CustomerRequestForm key={requestId ?? 'new'} requestId={requestId} />
}

interface CustomerRequestFormProps {
  requestId: string | undefined
}

function CustomerRequestForm({ requestId }: CustomerRequestFormProps) {
  const { token } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()
  const {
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
  } = useRequestForm(token, requestId)
  const origin = getRequestFormOrigin(location.state, isEdit)

  if (!token) {
    return null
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
          <Link className="secondary-link" to={origin.to}>
            {origin.label}
          </Link>
        </section>
      </div>
    )
  }

  return (
    <div className="workspace-page">
      <section className="workspace-hero">
        <div>
          <h1>{isEdit ? 'Edit request' : 'Request a service'}</h1>
          <p>Choose the job, describe the problem, and tell us where and when you need help.</p>
        </div>
      </section>

      <section className="workspace-card">
        <Link className="secondary-link" to={origin.to}>
          {origin.label}
        </Link>

        {hasUnpaidJob ? (
          <p className="form-error" role="alert">
            {UNPAID_JOB_MESSAGE}{' '}
            <Link to="/bookings">Open my bookings</Link>
          </p>
        ) : null}

        {categories.length === 0 ? (
          <p className="field-hint">No catalogue services are available yet.</p>
        ) : (
          <form className="stack-form" onSubmit={submit}>
            <ServicePicker
              categories={categories}
              services={categoryServices}
              categoryId={requestForm.categoryId}
              serviceId={requestForm.serviceId}
              onCategoryChange={selectCategory}
              onServiceChange={(serviceId) => updateField('serviceId', serviceId)}
            />

            <label>
              <RequiredLabel>Problem</RequiredLabel>
              <textarea
                value={requestForm.description}
                onChange={(event) => updateField('description', event.target.value)}
                placeholder="e.g. AC is running but not cooling"
                required
              />
            </label>

            {hasProfileAddress ? (
              <label className="checkbox-row">
                <input
                  type="checkbox"
                  checked={useProfileAddress}
                  onChange={(event) => toggleProfileAddress(event.target.checked)}
                />
                <span>
                  Use my profile address
                  <span className="field-hint">{formatPostalAddress(profileAddress)}</span>
                </span>
              </label>
            ) : (
              <p className="field-hint">
                Save an address on <Link to="/account">My profile</Link> to reuse it on later requests.
              </p>
            )}

            <AddressFields
              value={useProfileAddress && hasProfileAddress ? profileAddress : requestForm.address}
              previousAddress={savedAddress}
              hint="We use this address to find nearby providers. Area, road, and PIN code help us find the right locality."
              disabled={useProfileAddress && hasProfileAddress}
              onChange={(address) => updateField('address', address)}
            />

            <div className="form-grid">
              <label>
                <RequiredLabel>Preferred date</RequiredLabel>
                <input
                  type="date"
                  min={todayDateValue()}
                  max={lastBookableDateValue()}
                  value={requestForm.preferredDate}
                  onChange={(event) => updateField('preferredDate', event.target.value)}
                  required
                />
              </label>
              <label>
                <RequiredLabel>Preferred time</RequiredLabel>
                <select
                  value={requestForm.preferredTime}
                  onChange={(event) => updateField('preferredTime', event.target.value)}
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
              least {formatDuration(MINIMUM_LEAD_MINUTES)} from now so a provider has time to confirm.
            </span>

            <div className="action-row">
              <button
                type="submit"
                disabled={isSaving || hasUnpaidJob || categoryServices.length === 0 || !requestForm.serviceId}
              >
                {isSaving ? 'Saving...' : isEdit ? 'Save request' : 'Submit request'}
              </button>
              <button
                type="button"
                className="secondary-button"
                disabled={isSaving}
                onClick={() => navigate(origin.to)}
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
