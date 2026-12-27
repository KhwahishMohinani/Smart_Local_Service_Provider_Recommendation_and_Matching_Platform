import { useEffect, useMemo, useState } from 'react'
import {
  acceptProviderOffer,
  declineProviderOffer,
  getProviderOffers,
  type ProviderOffer,
} from '../api/bookingApi'
import { formatPreferredSlot } from '../customers/formatServiceRequest'
import { useAsyncData } from '../shared/useAsyncData'
import { toErrorMessage } from './useActionRunner'

const OFFERS_REFRESH_MS = 30_000

interface TimedOffer extends ProviderOffer {
  deadlineMs: number
}

export interface LiveOffer extends ProviderOffer {
  countdown: string
}

export type OfferResponse = 'accept' | 'decline'

export function useProviderOffers(token: string | null, onAccepted?: () => void) {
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

  async function respond(offer: ProviderOffer, action: OfferResponse) {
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
        onAccepted?.()
      } else {
        await declineProviderOffer(token, offer.offerId)
        setStatusMessage('Request declined. It has been passed to another provider.')
      }
      setOffers((current) => current?.filter((item) => item.offerId !== offer.offerId) ?? null)
    } catch (respondError) {
      setError(toErrorMessage(respondError, 'The request could not be updated.'))
    }

    await reload()
    setBusyOfferId(null)
  }

  const liveOffers: LiveOffer[] = (offers ?? [])
    .filter((offer) => offer.deadlineMs > now)
    .map(({ deadlineMs, ...offer }) => ({ ...offer, countdown: formatCountdown(deadlineMs - now) }))

  return { liveOffers, loadError, error, statusMessage, isLoading, busyOfferId, respond }
}

export type ProviderOffers = ReturnType<typeof useProviderOffers>

export function formatDistance(distanceKm: number): string {
  return `${distanceKm < 1 ? 'under 1' : distanceKm} km away`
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
