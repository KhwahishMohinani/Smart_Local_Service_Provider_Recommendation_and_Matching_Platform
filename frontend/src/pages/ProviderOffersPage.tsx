import { useEffect, useMemo, useState } from 'react'
import { Link } from 'react-router-dom'
import {
  acceptProviderOffer,
  declineProviderOffer,
  getProviderOffers,
  type ProviderOffer,
} from '../api/bookingApi'
import { useAuth } from '../auth/useAuth'
import { formatPreferredSlot } from '../customers/formatServiceRequest'
import { formatInr } from '../shared/formatInr'
import { useAsyncData } from '../shared/useAsyncData'

const OFFERS_REFRESH_MS = 30_000

interface TimedOffer extends ProviderOffer {
  deadlineMs: number
}

export function ProviderOffersPage() {
  const { token } = useAuth()
  const loadOffers = useMemo(() => (token ? () => getTimedOffers(token) : null), [token])
  const {
    data: offers,
    setData: setOffers,
    error: loadError,
    isLoading,
    reload,
  } = useAsyncData(loadOffers, 'Unable to load incoming requests.', OFFERS_REFRESH_MS)
  const [now, setNow] = useState(() => Date.now())
  const [error, setError] = useState('')
  const [statusMessage, setStatusMessage] = useState('')
  const [busyOfferId, setBusyOfferId] = useState<number | null>(null)

  useEffect(() => {
    const clockTimer = window.setInterval(() => setNow(Date.now()), 1_000)
    return () => window.clearInterval(clockTimer)
  }, [])

  if (!token) {
    return null
  }

  async function respond(offer: ProviderOffer, action: 'accept' | 'decline') {
    if (!token || busyOfferId !== null) {
      return
    }

    setError('')
    setStatusMessage('')
    setBusyOfferId(offer.offerId)

    try {
      if (action === 'accept') {
        await acceptProviderOffer(token, offer.offerId)
        setStatusMessage(`Booked: ${offer.serviceName} on ${formatPreferredSlot(offer.preferredDate, offer.preferredTime)}.`)
      } else {
        await declineProviderOffer(token, offer.offerId)
        setStatusMessage('Request declined. It has been passed to another provider.')
      }
      setOffers((current) => current?.filter((item) => item.offerId !== offer.offerId) ?? null)
    } catch (respondError) {
      setError(respondError instanceof Error ? respondError.message : 'The request could not be updated.')
    }

    await reload()
    setBusyOfferId(null)
  }

  const liveOffers = (offers ?? []).filter((offer) => offer.deadlineMs > now)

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
                    {offer.address} · {offer.distanceKm < 1 ? 'under 1' : offer.distanceKm} km away
                  </p>
                  <p>
                    {formatPreferredSlot(offer.preferredDate, offer.preferredTime)} · ₹{formatInr(offer.price)}
                  </p>
                  <div className="action-row">
                    <button
                      type="button"
                      disabled={busyOfferId !== null}
                      onClick={() => void respond(offer, 'accept')}
                    >
                      {busyOfferId === offer.offerId ? 'Please wait...' : 'Accept'}
                    </button>
                    <button
                      type="button"
                      className="secondary-button"
                      disabled={busyOfferId !== null}
                      onClick={() => void respond(offer, 'decline')}
                    >
                      Decline
                    </button>
                  </div>
                </div>
                <span className="status-pill status-pill-pending" aria-live="polite">
                  {formatCountdown(offer.deadlineMs - now)} left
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

/** Anchors the server's remaining time to this device's clock, so a wrong device clock cannot skew it. */
async function getTimedOffers(token: string): Promise<TimedOffer[]> {
  const offers = await getProviderOffers(token)
  const receivedAt = Date.now()
  return offers.map((offer) => ({ ...offer, deadlineMs: receivedAt + offer.remainingSeconds * 1000 }))
}

function formatCountdown(remainingMs: number): string {
  const totalSeconds = Math.max(0, Math.floor(remainingMs / 1000))
  const minutes = Math.floor(totalSeconds / 60)
  const seconds = String(totalSeconds % 60).padStart(2, '0')
  return `${minutes}:${seconds}`
}
