import { isUnpaidCompleted, type Booking } from '../api/bookingApi'
import { formatUtcDateTime } from '../customers/formatServiceRequest'
import { formatRupees } from '../shared/formatInr'
import { StatusPill } from './StatusPill'

interface BookingPaymentSectionProps {
  booking: Booking
  /** Shown when the job is not completed or payment has not started yet. */
  pendingHint: string
  unpaidHint: string
  paidFallbackHint: string
}

export function BookingPaymentSection({
  booking,
  pendingHint,
  unpaidHint,
  paidFallbackHint,
}: BookingPaymentSectionProps) {
  if (booking.status !== 'Completed' || !booking.paymentStatus) {
    if (booking.status === 'Cancelled') {
      return <p className="field-hint">—</p>
    }

    return <p className="field-hint">{pendingHint}</p>
  }

  return (
    <div>
      <StatusPill status={booking.paymentStatus} />
      <p className="field-hint">
        {isUnpaidCompleted(booking.status, booking.paymentStatus)
          ? unpaidHint
          : booking.paidAtUtc
            ? `Payment confirmed on ${formatUtcDateTime(booking.paidAtUtc)}.`
            : paidFallbackHint}
      </p>
    </div>
  )
}

export function customerPaymentHints(booking: Booking) {
  return {
    pendingHint: 'Pay the provider offline after the job is completed.',
    unpaidHint: `Pay ${formatRupees(booking.price)} to the provider offline.`,
    paidFallbackHint: 'The provider confirmed payment.',
  }
}

export function providerPaymentHints(booking: Booking) {
  return {
    pendingHint: '—',
    unpaidHint: `Collect ${formatRupees(booking.price)} from the customer, then mark this job paid.`,
    paidFallbackHint: 'Payment confirmed.',
  }
}

export function adminPaymentHints(booking: Booking) {
  return {
    pendingHint: '—',
    unpaidHint: `${formatRupees(booking.price)} is still waiting to be confirmed.`,
    paidFallbackHint: 'Payment confirmed.',
  }
}