import { Link } from 'react-router-dom'
import type { Booking } from '../../api/bookingApi'
import { formatLocalDateTime } from '../../customers/formatServiceRequest'
import { BookingDetails } from '../BookingDetails'
import { DashboardEmpty, DashboardPanel } from '../DashboardPanel'

export function NextBookingPanel({ booking }: { booking: Booking | null }) {
  return (
    <DashboardPanel title="Next booking" link={{ to: '/bookings', label: 'My bookings' }} isFeatured>
      {booking ? (
        <BookingDetails booking={booking} counterpartLabel="Provider" counterpartName={booking.providerBusinessName}>
          {booking.status === 'Accepted' ? <StartCode booking={booking} /> : null}
          {booking.matchReasons.length > 0 ? (
            <div className="dashboard-subsection">
              <h3>Why this provider</h3>
              <ul className="reason-list">
                {booking.matchReasons.map((reason) => (
                  <li key={reason}>{reason}</li>
                ))}
              </ul>
            </div>
          ) : null}
        </BookingDetails>
      ) : (
        <DashboardEmpty>You have no upcoming bookings.</DashboardEmpty>
      )}
    </DashboardPanel>
  )
}

function StartCode({ booking }: { booking: Booking }) {
  if (booking.startOtp) {
    return (
      <div className="start-code-box">
        <span className="field-hint">Start code</span>
        <p className="start-code">{booking.startOtp}</p>
        {booking.isStartOtpLocked ? (
          <p className="field-hint">
            Too many incorrect attempts. <Link to={`/bookings/${booking.id}`}>Generate a new code</Link>
          </p>
        ) : (
          <p className="field-hint">Share only when the provider arrives.</p>
        )}
      </div>
    )
  }

  if (booking.isStartWindowOpen) {
    return <p className="field-hint">Preparing your start code...</p>
  }

  if (booking.hasStartWindowClosed) {
    return <p className="field-hint">The start window has closed. This booking will be cancelled.</p>
  }

  return (
    <p className="field-hint">Your start code appears 15 minutes before {formatLocalDateTime(booking.slotStart)}.</p>
  )
}
