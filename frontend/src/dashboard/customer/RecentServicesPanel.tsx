import { Link } from 'react-router-dom'
import type { Booking } from '../../api/bookingApi'
import { StarRatingDisplay } from '../../components/StarRating'
import { formatLocalDateTime } from '../../customers/formatServiceRequest'
import { DashboardEmpty, DashboardPanel } from '../DashboardPanel'

export function RecentServicesPanel({ bookings, canRequest }: { bookings: Booking[]; canRequest: boolean }) {
  return (
    <DashboardPanel title="Recent services" link={{ to: '/bookings', label: 'View all' }}>
      {bookings.length === 0 ? (
        <DashboardEmpty>Your completed services will appear here.</DashboardEmpty>
      ) : (
        <ul className="dashboard-list">
          {bookings.map((booking) => (
            <li key={booking.id}>
              <div>
                <strong>
                  {booking.categoryName} · {booking.serviceName}
                </strong>
                <p className="field-hint">
                  {booking.providerBusinessName} · {formatLocalDateTime(booking.slotStart)}
                </p>
              </div>
              <div className="dashboard-list-actions">
                {booking.customerRatingStars !== null ? (
                  <StarRatingDisplay stars={booking.customerRatingStars} />
                ) : (
                  <span className="field-hint">Not rated</span>
                )}
                {canRequest ? (
                  <Link className="secondary-link" to={`/requests/new?copyFrom=${booking.serviceRequestId}`}>
                    Request again
                  </Link>
                ) : null}
              </div>
            </li>
          ))}
        </ul>
      )}
    </DashboardPanel>
  )
}
