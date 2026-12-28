import { useCallback, useRef, useState } from 'react'
import { Link } from 'react-router-dom'
import { rateOwnBooking, type Booking } from '../../api/bookingApi'
import { RateJobDialog } from '../../components/RateJobDialog'
import { UNPAID_JOB_MESSAGE } from '../../customers/unpaidJob'
import { toErrorMessage } from '../../providers/useActionRunner'

interface CustomerAlertProps {
  token: string
  hasUnpaidJob: boolean
  bookingToRate: Booking | null
  onRated: (booking: Booking) => void
}

export function CustomerAlert({ token, hasUnpaidJob, bookingToRate, onRated }: CustomerAlertProps) {
  const [bookingBeingRated, setBookingBeingRated] = useState<Booking | null>(null)
  const [isSaving, setIsSaving] = useState(false)
  const [ratingError, setRatingError] = useState('')
  const [statusMessage, setStatusMessage] = useState('')
  const statusMessageRef = useRef<HTMLParagraphElement>(null)
  const getStatusMessage = useCallback(() => statusMessageRef.current, [])

  async function saveRating(stars: number, comment: string) {
    if (!bookingBeingRated) {
      return
    }

    setRatingError('')
    setIsSaving(true)
    try {
      onRated(await rateOwnBooking(token, bookingBeingRated.id, stars, comment))
      setStatusMessage('Thanks for rating this job.')
      setBookingBeingRated(null)
    } catch (error) {
      setRatingError(toErrorMessage(error, 'The rating could not be saved.'))
    } finally {
      setIsSaving(false)
    }
  }

  return (
    <>
      {hasUnpaidJob ? (
        <p className="dashboard-alert dashboard-alert-warning" role="status">
          <span>{UNPAID_JOB_MESSAGE}</span>
          <Link to="/bookings">Open my bookings</Link>
        </p>
      ) : bookingToRate ? (
        <div className="dashboard-alert" role="status">
          <span>
            How was {bookingToRate.serviceName} with {bookingToRate.providerBusinessName}?
          </span>
          <div className="action-row">
            <button
              type="button"
              onClick={() => {
                setRatingError('')
                setStatusMessage('')
                setBookingBeingRated(bookingToRate)
              }}
            >
              Rate this job
            </button>
          </div>
        </div>
      ) : null}
      {statusMessage ? (
        <p ref={statusMessageRef} tabIndex={-1} className="status-message">
          {statusMessage}
        </p>
      ) : null}
      {bookingBeingRated ? (
        <RateJobDialog
          providerBusinessName={bookingBeingRated.providerBusinessName}
          serviceName={bookingBeingRated.serviceName}
          isBusy={isSaving}
          error={ratingError}
          getFallbackFocus={getStatusMessage}
          onConfirm={(stars, comment) => void saveRating(stars, comment)}
          onCancel={() => {
            if (!isSaving) {
              setBookingBeingRated(null)
            }
          }}
        />
      ) : null}
    </>
  )
}
