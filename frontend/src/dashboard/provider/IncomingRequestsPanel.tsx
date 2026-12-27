import { Link } from 'react-router-dom'
import { OfferActions } from '../../components/OfferActions'
import { formatPreferredSlot } from '../../customers/formatServiceRequest'
import { formatDistance, type ProviderOffers } from '../../providers/useProviderOffers'
import { formatRupees } from '../../shared/formatInr'
import { DashboardEmpty, DashboardError, DashboardPanel } from '../DashboardPanel'

const VISIBLE_OFFERS = 3

export function IncomingRequestsPanel({ offers }: { offers: ProviderOffers }) {
  const { liveOffers, loadError, error, statusMessage, isLoading, busyOfferId, respond } = offers

  return (
    <DashboardPanel title="Incoming requests" link={{ to: '/offers', label: 'View all' }}>
      {isLoading ? <DashboardEmpty>Loading incoming requests...</DashboardEmpty> : null}
      {!isLoading && !loadError && liveOffers.length === 0 ? (
        <DashboardEmpty>
          No requests are waiting for you. Requests only arrive for times inside your{' '}
          <Link to="/availability/weekly">working hours</Link>.
        </DashboardEmpty>
      ) : null}
      {liveOffers.length > 0 ? (
        <ul className="dashboard-list">
          {liveOffers.slice(0, VISIBLE_OFFERS).map((offer) => (
            <li key={offer.offerId} className="dashboard-list-stacked">
              <div className="booking-details-heading">
                <div>
                  <strong>
                    {offer.categoryName} · {offer.serviceName}
                  </strong>
                  <p className="field-hint">
                    {formatPreferredSlot(offer.preferredDate, offer.preferredTime)} · {formatDistance(offer.distanceKm)}{' '}
                    · {formatRupees(offer.price)}
                  </p>
                </div>
                <span className="status-pill status-pill-pending">{offer.countdown} left</span>
              </div>
              <OfferActions offer={offer} busyOfferId={busyOfferId} onRespond={respond} />
            </li>
          ))}
        </ul>
      ) : null}
      <DashboardError message={loadError || error} />
      {statusMessage ? (
        <p className="status-message" role="status">
          {statusMessage}
        </p>
      ) : null}
    </DashboardPanel>
  )
}
