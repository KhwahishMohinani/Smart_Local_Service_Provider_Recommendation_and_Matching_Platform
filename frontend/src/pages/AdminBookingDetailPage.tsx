import { useMemo, useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { ADMIN_BOOKINGS_ORIGIN, useAdminDetailOrigin } from '../admin/adminDetailOrigin'
import { getAdminBooking, isUnpaidCompleted, markAdminBookingPaid, type Booking } from '../api/bookingApi'
import { useAuth } from '../auth/useAuth'
import { BookingDetailPanels } from '../components/BookingDetailPanels'
import { BookingRatingCell } from '../components/BookingRatingCell'
import { ConfirmDialog } from '../components/ConfirmDialog'
import { DetailActions, DetailFallback, DetailItem, DetailMessages, DetailPage } from '../components/DetailPage'
import { StatusPill } from '../components/StatusPill'
import { formatUtcDateTime } from '../customers/formatServiceRequest'
import { toErrorMessage } from '../providers/useActionRunner'
import { formatRupees } from '../shared/formatInr'
import { useAsyncData } from '../shared/useAsyncData'

export function AdminBookingDetailPage() {
  const { token } = useAuth()
  const { bookingId } = useParams()
  const back = useAdminDetailOrigin(ADMIN_BOOKINGS_ORIGIN)
  const parsedId = Number(bookingId)
  const isValidId = Number.isInteger(parsedId) && parsedId > 0
  const loadBooking = useMemo(
    () => (token && isValidId ? () => getAdminBooking(token, parsedId) : null),
    [isValidId, parsedId, token],
  )
  const { data: booking, setData: setBooking, error: loadError, isLoading, reload } = useAsyncData(
    loadBooking,
    'Unable to load the booking.',
  )
  const [isConfirmingPaid, setIsConfirmingPaid] = useState(false)
  const [isSaving, setIsSaving] = useState(false)
  const [error, setError] = useState('')
  const [statusMessage, setStatusMessage] = useState('')

  if (!token) {
    return null
  }

  if (isValidId && isLoading) {
    return <DetailFallback back={back} message="Loading booking..." />
  }

  if (!booking) {
    return <DetailFallback back={back} message={loadError || 'The booking was not found.'} isError />
  }

  async function handleMarkPaid() {
    if (!token || !booking) {
      return
    }

    setError('')
    setStatusMessage('')
    setIsSaving(true)

    try {
      setBooking(await markAdminBookingPaid(token, booking.id))
      setStatusMessage('Payment marked as received. The customer can send a new request.')
    } catch (paidError) {
      setError(toErrorMessage(paidError, 'Payment could not be recorded.'))
      await reload()
    }

    setIsSaving(false)
    setIsConfirmingPaid(false)
  }

  const isUnpaid = isUnpaidCompleted(booking.status, booking.paymentStatus)

  return (
    <DetailPage
      back={back}
      eyebrow={`Booking · ${booking.categoryName}`}
      title={booking.serviceName}
      status={booking.status}
      description={booking.description}
      actions={
        isUnpaid ? (
          <DetailActions
            actions={[{ id: 'paid', label: 'Mark paid', onSelect: () => setIsConfirmingPaid(true) }]}
            isBusy={isSaving}
          />
        ) : null
      }
    >
      <DetailMessages error={error || loadError} statusMessage={statusMessage} />

      <BookingDetailPanels
        booking={booking}
        counterpartLabel="Customer"
        counterpartName={booking.customerName}
        extraOverview={
          <DetailItem label="Provider">
            <Link to={`/providers/${booking.providerProfileId}`}>{booking.providerBusinessName}</Link>
          </DetailItem>
        }
        overviewLink={{ to: `/admin/requests/${booking.serviceRequestId}`, label: 'View request' }}
        showMatchReasons
        progress={
          <>
            {booking.status === 'Cancelled' && booking.hasStartWindowClosed ? (
              <DetailItem label="Arrival">
                <p className="field-hint">The start window closed before this job began.</p>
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

      {isConfirmingPaid ? (
        <ConfirmDialog
          title="Mark this job paid?"
          message={`Confirm ${formatRupees(booking.price)} was received for ${booking.customerName}'s ${booking.serviceName} job.`}
          confirmLabel="Mark paid"
          cancelLabel="Not yet"
          isBusy={isSaving}
          onConfirm={() => void handleMarkPaid()}
          onCancel={() => setIsConfirmingPaid(false)}
        />
      ) : null}
    </DetailPage>
  )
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
          ? `${formatRupees(booking.price)} is still waiting to be confirmed.`
          : booking.paidAtUtc
            ? `Payment confirmed on ${formatUtcDateTime(booking.paidAtUtc)}.`
            : 'Payment confirmed.'}
      </p>
    </div>
  )
}
