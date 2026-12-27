import type { Booking } from '../../api/bookingApi'
import { BookingRatingCell } from '../../components/BookingRatingCell'
import { DashboardEmpty, DashboardPanel } from '../DashboardPanel'

export function RecentReviewsPanel({ reviews }: { reviews: Booking[] }) {
  return (
    <DashboardPanel title="Recent reviews" link={{ to: '/jobs', label: 'View all' }}>
      {reviews.length === 0 ? (
        <DashboardEmpty>Customer ratings will appear here after paid jobs are rated.</DashboardEmpty>
      ) : (
        <ul className="dashboard-list">
          {reviews.map((review) => (
            <li key={review.id} className="dashboard-list-stacked">
              <p className="field-hint">
                <strong>{review.customerName}</strong> · {review.serviceName}
              </p>
              <BookingRatingCell stars={review.customerRatingStars} comment={review.customerRatingComment} />
            </li>
          ))}
        </ul>
      )}
    </DashboardPanel>
  )
}
