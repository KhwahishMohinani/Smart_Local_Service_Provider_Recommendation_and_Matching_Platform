import type { ReactNode } from 'react'
import type { Booking } from '../api/bookingApi'
import { StatusPill } from '../components/StatusPill'
import { formatLocalDateTime } from '../customers/formatServiceRequest'
import { formatRupees } from '../shared/formatInr'

interface BookingDetailsProps {
  booking: Booking
  counterpartLabel: string
  counterpartName: string
  children?: ReactNode
}

export function BookingDetails({ booking, counterpartLabel, counterpartName, children }: BookingDetailsProps) {
  return (
    <div className="booking-details">
      <div className="booking-details-heading">
        <div>
          <strong>
            {booking.categoryName} · {booking.serviceName}
          </strong>
          <p className="field-hint">{booking.description}</p>
        </div>
        <StatusPill status={booking.status} />
      </div>
      <dl className="booking-details-list">
        <div>
          <dt>{counterpartLabel}</dt>
          <dd>{counterpartName}</dd>
        </div>
        <div>
          <dt>Slot</dt>
          <dd>{formatLocalDateTime(booking.slotStart)}</dd>
        </div>
        <div>
          <dt>Address</dt>
          <dd>{booking.address}</dd>
        </div>
        <div>
          <dt>Price</dt>
          <dd>{formatRupees(booking.price)}</dd>
        </div>
      </dl>
      {children}
    </div>
  )
}
