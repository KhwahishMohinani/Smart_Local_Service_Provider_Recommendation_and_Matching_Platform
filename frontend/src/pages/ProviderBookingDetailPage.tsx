import { useParams } from 'react-router-dom'
import { isUnpaidCompleted, type Booking } from '../api/bookingApi'
import { useAuth } from '../auth/useAuth'
import { BookingDetailPanels } from '../components/BookingDetailPanels'
import { BookingRatingCell } from '../components/BookingRatingCell'
import { DetailActions, DetailFallback, DetailItem, DetailMessages, DetailPage } from '../components/DetailPage'
import { StatusPill } from '../components/StatusPill'
import { formatUtcDateTime } from '../customers/formatServiceRequest'
import { useProviderBookings } from '../providers/useProviderBookings'
import { formatRupees } from '../shared/formatInr'

const BACK = { to: '/jobs', label: 'My jobs' }

export function ProviderBookingDetailPage() {
  const { token } = useAuth()
  const { bookingId } = useParams()
  const parsedId = Number(bookingId)
  const { bookings, loadError, isLoading, error, statusMessage, isSaving, getActions, dialogs } =
    useProviderBookings(token, parsedId)
  const booking = bookings?.find((item) => item.id === parsedId)

  if (!token) {
    return null
  }

  if (isLoading) {
    return <DetailFallback back={BACK} message="Loading job..." />
  }

  if (!booking) {
    return <DetailFallback back={BACK} message={loadError || 'The job was not found.'} isError />
  }

  const actions = getActions(booking)
  const arrival = arrivalHint(booking)

  return (
    <DetailPage
      back={BACK}
      eyebrow={`Job · ${booking.categoryName}`}
      title={booking.serviceName}
      status={booking.status}
      description={booking.description}
      actions={actions.length > 0 ? <DetailActions actions={actions} isBusy={isSaving} /> : null}
    >
      <DetailMessages error={error || loadError} statusMessage={statusMessage} />

      <BookingDetailPanels
        booking={booking}
        counterpartLabel="Customer"
        counterpartName={booking.customerName}
        progress={
          <>
            {arrival ? (
              <DetailItem label="Arrival">
                <p className="field-hint">{arrival}</p>
              </DetailItem>
            ) : null}
            {booking.startedAtUtc ? (
              <DetailItem label="Started">{formatUtcDateTime(booking.startedAtUtc)}</DetailItem>
            ) : null}
            <DetailItem label="Payment">
              <Payment booking={booking} />
            </DetailItem>
            <DetailItem label="Rating">
              <BookingRatingCell
                stars={booking.customerRatingStars}
                comment={booking.customerRatingComment}
                emptyHint={
                  booking.status === 'Completed' && booking.paymentStatus === 'Paid' ? 'Not rated yet' : '—'
                }
                showFullComment
              />
            </DetailItem>
          </>
        }
      />

      {dialogs}
    </DetailPage>
  )
}

function arrivalHint(booking: Booking): string | null {
  if (booking.status === 'Cancelled' && booking.hasStartWindowClosed) {
    return 'The start window closed before this job began.'
  }

  if (booking.status !== 'Accepted') {
    return null
  }

  if (booking.isStartWindowOpen) {
    return 'Ask the customer for the start code.'
  }

  if (booking.hasStartWindowClosed) {
    return 'The start window has closed. This job will be cancelled.'
  }

  return 'Start opens 15 minutes before the slot.'
}

function Payment({ booking }: { booking: Booking }) {
  if (booking.status !== 'Completed' || !booking.paymentStatus) {
    return <p className="field-hint">—</p>
  }

  return (
    <div>
      <StatusPill status={booking.paymentStatus} />
      <p className="field-hint">
        {isUnpaidCompleted(booking.status, booking.paymentStatus)
          ? `Collect ${formatRupees(booking.price)} from the customer, then mark this job paid.`
          : booking.paidAtUtc
            ? `Payment confirmed on ${formatUtcDateTime(booking.paidAtUtc)}.`
            : 'Payment confirmed.'}
      </p>
    </div>
  )
}
