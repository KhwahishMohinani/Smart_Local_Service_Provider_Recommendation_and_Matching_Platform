import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { getOwnServiceRequests, type ServiceRequest } from '../api/serviceRequestApi'
import { useAuth } from '../auth/useAuth'
import { formatInr, formatPreferredSlot, isOpenRequest } from '../customers/formatServiceRequest'
import { StatusPill } from './StatusPill'

export function CustomerDashboard() {
  const { user, token } = useAuth()
  const [requests, setRequests] = useState<ServiceRequest[]>([])
  const [error, setError] = useState('')
  const [isLoading, setIsLoading] = useState(true)

  useEffect(() => {
    if (!token) {
      return
    }

    let isMounted = true

    async function loadRequests() {
      if (!token) {
        return
      }

      try {
        const loadedRequests = await getOwnServiceRequests(token)
        if (isMounted) {
          setRequests(loadedRequests)
        }
      } catch (loadError) {
        if (isMounted) {
          setError(loadError instanceof Error ? loadError.message : 'Unable to load your requests.')
        }
      } finally {
        if (isMounted) {
          setIsLoading(false)
        }
      }
    }

    void loadRequests()
    return () => {
      isMounted = false
    }
  }, [token])

  if (!user || !token) {
    return null
  }

  const openRequests = requests.filter((request) => isOpenRequest(request.status))

  return (
    <div className="workspace-page">
      <section className="workspace-hero">
        <div>
          <h1>Welcome, {user.fullName}</h1>
          <p>Request a service, then come back here to review or update an open request.</p>
        </div>
        <Link className="primary-link" to="/requests/new">
          Request a service
        </Link>
      </section>

      <section className="workspace-card">
        <div className="section-heading">
          <div>
            <p className="role-pill">Customer</p>
            <h2>Your open requests</h2>
          </div>
          <Link className="secondary-link" to="/requests">
            View all requests
          </Link>
        </div>

        {isLoading ? <p>Loading requests...</p> : null}
        {!isLoading && openRequests.length === 0 ? (
          <p className="field-hint">You have no open requests yet.</p>
        ) : null}
        <ul className="item-list">
          {openRequests.map((request) => (
            <li key={request.id}>
              <div className="section-heading">
                <div>
                  <strong>
                    {request.categoryName} · {request.serviceName}
                  </strong>
                  <p>{request.description}</p>
                  <p>
                    {request.address} · {formatPreferredSlot(request.preferredDate, request.preferredTime)}
                  </p>
                  <p>
                    Published price ₹{formatInr(request.customerPrice)}
                    {request.budget !== null ? ` · Budget ₹${formatInr(request.budget)}` : ''}
                  </p>
                </div>
                <StatusPill status={request.status} />
              </div>
              <Link to={`/requests/${request.id}/recommendations`}>View recommendations</Link>
              {' · '}
              <Link to={`/requests/${request.id}/edit`}>Edit request</Link>
            </li>
          ))}
        </ul>
        {error ? <p className="form-error" role="alert">{error}</p> : null}
      </section>
    </div>
  )
}
