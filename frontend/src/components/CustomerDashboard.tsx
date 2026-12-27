import { Link } from 'react-router-dom'
import { useAuth } from '../auth/useAuth'
import { formatPreferredSlot, isOpenRequest } from '../customers/formatServiceRequest'
import { useOwnServiceRequests } from '../customers/useOwnServiceRequests'
import { formatInr } from '../shared/formatInr'
import { StatusPill } from './StatusPill'

export function CustomerDashboard() {
  const { user, token } = useAuth()
  const { requests, error, isLoading } = useOwnServiceRequests(token)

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
        {!isLoading && !error && openRequests.length === 0 ? (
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
                  <p>Price ₹{formatInr(request.customerPrice)}</p>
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
