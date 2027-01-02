import { useParams } from 'react-router-dom'
import type { Booking } from '../api/bookingApi'
import { useAuth } from '../auth/useAuth'
import { BookingDetailPanels } from '../components/BookingDetailPanels'
import { BookingRatingCell } from '../components/BookingRatingCell'
import { DetailActions, DetailFallback, DetailItem, DetailMessages, DetailPage } from '../components/DetailPage'
import { formatUtcDateTime } from '../customers/formatServiceRequest'
import {
  BookingPaymentSection,
  providerPaymentHints,
} from '../components/BookingPaymentSection'
import { ProviderBookingDialogs } from '../providers/ProviderBookingDialogs'
import { useProviderBookings } from '../providers/useProviderBookings'

const BACK = { to: '/jobs', label: 'My jobs' }

export function ProviderBookingDetailPage() {
  const { token } = useAuth()
  const { bookingId } = useParams()
  const parsedId = Number(bookingId)
  const { bookings, loadError, isLoading, isSaving, getActions, dialogProps } =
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
      <DetailMessages error={loadError} />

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
              <BookingPaymentSection booking={booking} {...providerPaymentHints(booking)} />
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

      <ProviderBookingDialogs {...dialogProps} />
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

  if (booking.isStartOtpLocked) {
    return 'Too many incorrect start codes. This job can no longer be started.'
  }

  if (booking.isStartWindowOpen) {
    return 'Ask the customer for the start code.'
  }

  if (booking.hasStartWindowClosed) {
    return 'The start window has closed. This job will be cancelled.'
  }

  return 'Start opens 15 minutes before the slot.'
}

