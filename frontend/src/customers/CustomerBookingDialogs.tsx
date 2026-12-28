import type { Booking } from '../api/bookingApi'
import { ConfirmDialog } from '../components/ConfirmDialog'
import { RateJobDialog } from '../components/RateJobDialog'

export interface CustomerBookingDialogState {
  bookingPendingCancel: Booking | null
  bookingPendingRate: Booking | null
  isSaving: boolean
  ratingError: string
  getStatusMessage: () => HTMLParagraphElement | null
  onConfirmCancel: () => void
  onCancelCancel: () => void
  onConfirmRate: (stars: number, comment: string) => void
  onCancelRate: () => void
}

export function CustomerBookingDialogs({
  bookingPendingCancel,
  bookingPendingRate,
  isSaving,
  ratingError,
  getStatusMessage,
  onConfirmCancel,
  onCancelCancel,
  onConfirmRate,
  onCancelRate,
}: CustomerBookingDialogState) {
  return (
    <>
      {bookingPendingCancel ? (
        <ConfirmDialog
          title="Cancel this booking?"
          message={`${bookingPendingCancel.providerBusinessName} will be told the job is off, and the request will be closed.`}
          confirmLabel="Cancel booking"
          cancelLabel="Keep booking"
          isBusy={isSaving}
          onConfirm={onConfirmCancel}
          onCancel={onCancelCancel}
        />
      ) : null}

      {bookingPendingRate ? (
        <RateJobDialog
          providerBusinessName={bookingPendingRate.providerBusinessName}
          serviceName={bookingPendingRate.serviceName}
          isBusy={isSaving}
          error={ratingError}
          getFallbackFocus={getStatusMessage}
          onConfirm={onConfirmRate}
          onCancel={onCancelRate}
        />
      ) : null}
    </>
  )
}