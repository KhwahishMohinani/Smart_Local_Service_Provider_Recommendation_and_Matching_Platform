import type { ReactNode } from 'react'
import type { Booking } from '../api/bookingApi'
import { formatSlotRange, formatUtcDateTime } from '../customers/formatServiceRequest'
import { DashboardPanel } from '../dashboard/DashboardPanel'
import { formatStatus } from '../providers/formatStatus'
import { formatRupees } from '../shared/formatInr'
import { DetailItem } from './DetailPage'

interface BookingDetailPanelsProps {
  booking: Booking
  counterpartLabel: string
  counterpartName: ReactNode
  extraOverview?: ReactNode
  overviewLink?: { to: string; label: string }
  showMatchReasons?: boolean
  /** Items for the progress panel, rendered as DetailItem elements. */
  progress: ReactNode
}

export function BookingDetailPanels({
  booking,
  counterpartLabel,
  counterpartName,
  extraOverview,
  overviewLink,
  showMatchReasons = false,
  progress,
}: BookingDetailPanelsProps) {
  return (
    <>
      <div className="provider-detail-columns">
        <DashboardPanel title="Overview" link={overviewLink}>
          <dl className="detail-list">
            <DetailItem label={counterpartLabel}>{counterpartName}</DetailItem>
            {extraOverview}
            <DetailItem label="Slot">{formatSlotRange(booking.slotStart, booking.slotEnd)}</DetailItem>
            <DetailItem label="Address">{booking.address}</DetailItem>
            <DetailItem label="Price">{formatRupees(booking.price)}</DetailItem>
            <DetailItem label="Booked on">{formatUtcDateTime(booking.createdAtUtc)}</DetailItem>
          </dl>
          {showMatchReasons && booking.matchReasons.length > 0 ? (
            <div className="dashboard-subsection">
              <h3>Why this provider</h3>
              <ul className="reason-list">
                {booking.matchReasons.map((reason) => (
                  <li key={reason}>{reason}</li>
                ))}
              </ul>
            </div>
          ) : null}
        </DashboardPanel>

        <DashboardPanel title="Progress">
          <dl className="detail-list">{progress}</dl>
        </DashboardPanel>
      </div>

      {booking.history.length > 0 ? (
        <DashboardPanel title="Status history">
          <ol className="status-history">
            {booking.history.map((change, index) => (
              <li key={`${change.changedAtUtc}-${index}`}>
                <strong>{formatStatus(change.toStatus)}</strong>
                <span className="field-hint">
                  {formatUtcDateTime(change.changedAtUtc)} · by {change.changedBy}
                </span>
              </li>
            ))}
          </ol>
        </DashboardPanel>
      ) : null}
    </>
  )
}
