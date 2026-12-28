import { Link } from 'react-router-dom'
import { useAuth } from '../auth/useAuth'
import { OfferActions } from '../components/OfferActions'
import { formatPreferredSlot } from '../customers/formatServiceRequest'
import { formatDistance, useProviderOffers } from '../providers/useProviderOffers'
import { formatInr } from '../shared/formatInr'

export function ProviderOffersPage() {
  const { token } = useAuth()
  const { liveOffers, loadError, error, statusMessage, isLoading, busyOfferId, respond } = useProviderOffers(token)

  if (!token) {
    return null
  }

  if (isLoading) {
    return (
      <section className="workspace-card">
        <p>Loading incoming requests...</p>
      </section>
    )
  }

  return (
    <div className="workspace-page">
      <section className="workspace-hero">
        <div>
          <p className="eyebrow">Provider</p>
          <h1>Incoming requests</h1>
          <p>
            Customers near you who need a service you offer. Accept before the timer runs out, or the request goes
            to the next provider.
          </p>
        </div>
        <Link className="secondary-link" to="/jobs">
          My jobs
        </Link>
      </section>

      <section className="workspace-card">
        {liveOffers.length === 0 ? (
          loadError ? null : (
            <p className="field-hint">
              No requests are waiting for you. Requests only arrive for times inside your{' '}
              <Link to="/availability/weekly">working hours</Link>.
            </p>
          )
        ) : (
          <ul className="item-list">
            {liveOffers.map((offer) => (
              <li key={offer.offerId}>
                <div>
                  <strong>
                    {offer.categoryName} · {offer.serviceName}
                  </strong>
                  <p>{offer.description}</p>
                  <p>
                    {offer.address} · {formatDistance(offer.distanceKm)}
                  </p>
                  <p>
                    {formatPreferredSlot(offer.preferredDate, offer.preferredTime)} · ₹{formatInr(offer.price)}
                  </p>
                  <OfferActions offer={offer} busyOfferId={busyOfferId} onRespond={respond} />
                </div>
                <span className="status-pill status-pill-pending" aria-live="polite">
                  {offer.countdown} left
                </span>
              </li>
            ))}
          </ul>
        )}
        {loadError ? <p className="form-error" role="alert">{loadError}</p> : null}
        {error ? <p className="form-error" role="alert">{error}</p> : null}
        {statusMessage ? <p className="status-message">{statusMessage}</p> : null}
      </section>
    </div>
  )
}
