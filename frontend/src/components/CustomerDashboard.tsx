import { Link } from 'react-router-dom'
import { useAuth } from '../auth/useAuth'
import {
  formatPreferredSlot,
  isActiveRequest,
  isChangeableRequest,
} from '../customers/formatServiceRequest'
import { UNPAID_JOB_MESSAGE } from '../customers/unpaidJob'
import { useHasUnpaidCompletedBooking } from '../customers/useHasUnpaidCompletedBooking'
import { useOwnServiceRequests } from '../customers/useOwnServiceRequests'
import { formatInr } from '../shared/formatInr'
import { StatusPill } from './StatusPill'

export function CustomerDashboard() {
  const { user, token } = useAuth()
  const { requests, error, isLoading } = useOwnServiceRequests(token)
  const hasUnpaidJob = useHasUnpaidCompletedBooking(token)

  if (!user || !token) {
    return null
  }

  const activeRequests = requests.filter((request) => isActiveRequest(request.status))

  return (
    <div className="workspace-page">
      <section className="workspace-hero">
        <div>
          <h1>Welcome, {user.fullName}</h1>
          <p>
            {hasUnpaidJob
              ? UNPAID_JOB_MESSAGE
              : 'Request a service and we will match you with a verified provider nearby.'}
          </p>
        </div>
        {hasUnpaidJob ? (
          <Link className="secondary-link" to="/bookings">
            View unpaid job
          </Link>
        ) : (
          <Link className="primary-link" to="/requests/new">
            Request a service
          </Link>
        )}
      </section>

      {hasUnpaidJob ? (
        <section className="workspace-card">
          <p className="form-error" role="status">
            {UNPAID_JOB_MESSAGE}{' '}
            <Link to="/bookings">Open my bookings</Link>
          </p>
        </section>
      ) : null}

      <section className="workspace-card">
        <div className="section-heading">
          <div>
            <p className="role-pill">Customer</p>
            <h2>Your active requests</h2>
          </div>
          <Link className="secondary-link" to="/requests">
            View all requests
          </Link>
        </div>

        {isLoading ? <p>Loading requests...</p> : null}
        {!isLoading && !error && activeRequests.length === 0 ? (
          <p className="field-hint">You have no active requests yet.</p>
        ) : null}
        <ul className="item-list">
          {activeRequests.map((request) => (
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
                  {request.matchedProvider ? <p>Matched with {request.matchedProvider.businessName}</p> : null}
                  {request.matchedProvider?.bookingStatus === 'Completed' && request.matchedProvider.paymentStatus ? (
                    <p>
                      Payment: <StatusPill status={request.matchedProvider.paymentStatus} />
                    </p>
                  ) : null}
                </div>
                <StatusPill status={request.matchedProvider?.bookingStatus ?? request.status} />
              </div>
              <Link to={`/requests/${request.id}`}>View status</Link>
              {isChangeableRequest(request.status) ? (
                <>
                  {' · '}
                  <Link to={`/requests/${request.id}/edit`}>Edit request</Link>
                </>
              ) : null}
            </li>
          ))}
        </ul>
        {error ? <p className="form-error" role="alert">{error}</p> : null}
      </section>
    </div>
  )
}
