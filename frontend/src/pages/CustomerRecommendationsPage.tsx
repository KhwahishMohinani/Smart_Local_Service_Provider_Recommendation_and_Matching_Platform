import { useEffect, useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import {
  getOwnServiceRequest,
  getServiceRequestRecommendations,
  type RecommendedProvider,
  type ServiceRequest,
} from '../api/serviceRequestApi'
import { useAuth } from '../auth/useAuth'
import { formatPreferredSlot } from '../customers/formatServiceRequest'
import { formatInr } from '../shared/formatInr'

export function CustomerRecommendationsPage() {
  const { token } = useAuth()
  const { requestId } = useParams()
  const [request, setRequest] = useState<ServiceRequest | null>(null)
  const [providers, setProviders] = useState<RecommendedProvider[]>([])
  const [error, setError] = useState('')
  const [isLoading, setIsLoading] = useState(true)

  useEffect(() => {
    const id = Number(requestId)
    if (!token || !Number.isInteger(id) || id <= 0) {
      return
    }

    let isMounted = true

    async function loadRecommendations() {
      if (!token) {
        return
      }

      try {
        const [loadedRequest, loadedProviders] = await Promise.all([
          getOwnServiceRequest(token, id),
          getServiceRequestRecommendations(token, id),
        ])
        if (isMounted) {
          setRequest(loadedRequest)
          setProviders(loadedProviders)
        }
      } catch (loadError) {
        if (isMounted) {
          setError(loadError instanceof Error ? loadError.message : 'Unable to load recommendations.')
        }
      } finally {
        if (isMounted) {
          setIsLoading(false)
        }
      }
    }

    void loadRecommendations()
    return () => {
      isMounted = false
    }
  }, [token, requestId])

  if (!token) {
    return null
  }

  if (isLoading) {
    return (
      <section className="workspace-card">
        <p>Finding providers near you...</p>
      </section>
    )
  }

  return (
    <div className="workspace-page">
      <section className="workspace-hero">
        <div>
          <p className="eyebrow">Customer</p>
          <h1>Recommended providers</h1>
          {request ? (
            <p>
              {request.categoryName} · {request.serviceName} at {request.address} ·{' '}
              {formatPreferredSlot(request.preferredDate, request.preferredTime)}
            </p>
          ) : (
            <p>Providers ranked for your request.</p>
          )}
        </div>
        <Link className="secondary-link" to="/requests">
          Back to my requests
        </Link>
      </section>

      <section className="workspace-card">
        {error ? <p className="form-error" role="alert">{error}</p> : null}

        {!error && providers.length === 0 ? (
          <p className="field-hint">
            No verified provider is available for this service near your address right now. Try again later or
            edit your request.
          </p>
        ) : null}

        {providers.length > 0 ? (
          <>
            <p className="field-hint">
              Providers are ranked by distance, rating and experience. Every provider charges the published
              price{request ? ` of ₹${formatInr(request.customerPrice)}` : ''}.
            </p>
            <ul className="item-list">
              {providers.map((provider, index) => (
                <li key={provider.providerId}>
                  <div className="section-heading">
                    <div>
                      <strong>
                        {index + 1}. {provider.businessName}
                      </strong>
                      {provider.description ? <p>{provider.description}</p> : null}
                      <p>{provider.reasons.join(' · ')}</p>
                      <p>Price ₹{formatInr(provider.price)}</p>
                    </div>
                    <span className="status-pill status-pill-verified">{provider.matchScore}% match</span>
                  </div>
                </li>
              ))}
            </ul>
          </>
        ) : null}
      </section>
    </div>
  )
}
