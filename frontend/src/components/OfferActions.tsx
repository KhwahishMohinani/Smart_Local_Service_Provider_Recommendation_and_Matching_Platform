import type { ProviderOffer } from '../api/bookingApi'
import type { OfferResponse } from '../providers/useProviderOffers'

interface OfferActionsProps {
  offer: ProviderOffer
  busyOfferId: number | null
  onRespond: (offer: ProviderOffer, action: OfferResponse) => Promise<void>
}

export function OfferActions({ offer, busyOfferId, onRespond }: OfferActionsProps) {
  return (
    <div className="action-row">
      <button type="button" disabled={busyOfferId !== null} onClick={() => void onRespond(offer, 'accept')}>
        {busyOfferId === offer.offerId ? 'Please wait...' : 'Accept'}
      </button>
      <button
        type="button"
        className="secondary-button"
        disabled={busyOfferId !== null}
        onClick={() => void onRespond(offer, 'decline')}
      >
        Decline
      </button>
    </div>
  )
}
