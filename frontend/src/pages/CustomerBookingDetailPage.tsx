import { useParams } from 'react-router-dom'
import { isUnpaidCompleted, type Booking } from '../api/bookingApi'
import { useAuth } from '../auth/useAuth'
import { BookingDetailPanels } from '../components/BookingDetailPanels'
import { BookingRatingCell } from '../components/BookingRatingCell'
import { DetailActions, DetailFallback, DetailItem, DetailMessages, DetailPage } from '../components/DetailPage'
import { StatusPill } from '../components/StatusPill'
import { formatLocalDateTime, formatUtcDateTime } from '../customers/formatServiceRequest'
import { useCustomerBookings } from '../customers/useCustomerBookings'
import { formatRupees } from '../shared/formatInr'

const BACK = { to: '/bookings', label: 'My bookings' }

export function CustomerBookingDetailPage() {
  const { token } = useAuth()
  const { bookingId } = useParams()
  const parsedId = Number(bookingId)
  const { bookings, loadError, isLoading, error, statusMessage, statusMessageRef, isSaving, getActions, regenerateCode, dialogs } =
    useCustomerBookings(token, parsedId)
  const booking = bookings?.find((item) => item.id === parsedId)

  if (!token) {
    return null
  }

  if (isLoading) {
    return <DetailFallback back={BACK} message="Loading booking..." />
  }

  if (!booking) {
    return <DetailFallback back={BACK} message={loadError || 'The booking was not found.'} isError />
  }

  const actions = getActions(booking)

  return (
    <DetailPage
      back={BACK}
      eyebrow={`Booking · ${booking.categoryName}`}
      title={booking.serviceName}
      status={booking.status}
      description={booking.description}
      actions={actions.length > 0 ? <DetailActions actions={actions} isBusy={isSaving} /> : null}
    >
      <DetailMessages error={error || loadError} statusMessage={statusMessage} statusRef={statusMessageRef} />

      <BookingDetailPanels
        booking={booking}
        counterpartLabel="Provider"
        counterpartName={booking.providerBusinessName}
        overviewLink={{ to: `/requests/${booking.serviceRequestId}`, label: 'View request' }}
        showMatchReasons
        progress={
          <>
            {booking.status === 'Accepted' || (booking.status === 'Cancelled' && booking.hasStartWindowClosed) ? (
              <DetailItem label="Start code">
                <StartCode booking={booking} />
                {booking.status === 'Accepted' && booking.isStartWindowOpen ? (
                  <button
                    type="button"
                    className="secondary-button detail-inline-action"
                    disabled={isSaving}
                    onClick={() => void regenerateCode(booking)}
                  >
                    Generate new code
                  </button>
                ) : null}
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
                emptyHint={ratingHint(booking)}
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

function ratingHint(booking: Booking): string {
  if (booking.canRate) {
    return 'Ready to rate'
  }

  if (booking.status === 'Cancelled') {
    return '—'
  }

  return 'You can rate this job after payment is confirmed.'
}

function Payment({ booking }: { booking: Booking }) {
  if (booking.status !== 'Completed' || !booking.paymentStatus) {
    return (
      <p className="field-hint">
        {booking.status === 'Cancelled' ? '—' : 'Pay the provider offline after the job is completed.'}
      </p>
    )
  }

  return (
    <div>
      <StatusPill status={booking.paymentStatus} />
      <p className="field-hint">
        {isUnpaidCompleted(booking.status, booking.paymentStatus)
          ? `Pay ${formatRupees(booking.price)} to the provider offline.`
          : booking.paidAtUtc
            ? `Payment confirmed on ${formatUtcDateTime(booking.paidAtUtc)}.`
            : 'The provider confirmed payment.'}
      </p>
    </div>
  )
}

function StartCode({ booking }: { booking: Booking }) {
  if (booking.status === 'Cancelled') {
    return <p className="field-hint">The start window closed before this job began.</p>
  }

  if (booking.startOtp) {
    return (
      <div className="start-code-box">
        <p className="start-code">{booking.startOtp}</p>
        <p className="field-hint">
          {booking.isStartOtpLocked
            ? 'Too many incorrect attempts. Generate a new code.'
            : 'Share only when the provider arrives.'}
        </p>
      </div>
    )
  }

  if (booking.isStartWindowOpen) {
    return <p className="field-hint">Preparing your start code...</p>
  }

  if (booking.hasStartWindowClosed) {
    return <p className="field-hint">The start window has closed. This booking will be cancelled.</p>
  }

  return <p className="field-hint">Appears 15 minutes before {formatLocalDateTime(booking.slotStart)}.</p>
}
