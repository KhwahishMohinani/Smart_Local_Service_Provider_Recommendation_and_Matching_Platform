import type { Booking } from '../api/bookingApi'
import { ConfirmDialog } from '../components/ConfirmDialog'
import { StartJobDialog } from '../components/StartJobDialog'
import { formatInr } from '../shared/formatInr'

export interface ProviderBookingDialogState {
  bookingPendingStart: Booking | null
  bookingPendingPaid: Booking | null
  bookingPendingComplete: Booking | null
  bookingPendingCancel: Booking | null
  isSaving: boolean
  startError: string
  onConfirmStart: (otp: string) => void
  onCancelStart: () => void
  onConfirmPaid: () => void
  onCancelPaid: () => void
  onConfirmComplete: () => void
  onCancelComplete: () => void
  onConfirmCancel: () => void
  onCancelCancelJob: () => void
}

export function ProviderBookingDialogs({
  bookingPendingStart,
  bookingPendingPaid,
  bookingPendingComplete,
  bookingPendingCancel,
  isSaving,
  startError,
  onConfirmStart,
  onCancelStart,
  onConfirmPaid,
  onCancelPaid,
  onConfirmComplete,
  onCancelComplete,
  onConfirmCancel,
  onCancelCancelJob,
}: ProviderBookingDialogState) {
  return (
    <>
      {bookingPendingStart ? (
        <StartJobDialog
          customerName={bookingPendingStart.customerName}
          isBusy={isSaving}
          error={startError}
          onConfirm={onConfirmStart}
          onCancel={onCancelStart}
        />
      ) : null}

      {bookingPendingPaid ? (
        <ConfirmDialog
          title="Mark this job paid?"
          message={`Confirm you received ₹${formatInr(bookingPendingPaid.price)} from ${bookingPendingPaid.customerName}.`}
          confirmLabel="Mark paid"
          cancelLabel="Not yet"
          isBusy={isSaving}
          onConfirm={onConfirmPaid}
          onCancel={onCancelPaid}
        />
      ) : null}

      {bookingPendingComplete ? (
        <ConfirmDialog
          title="Mark this job completed?"
          message={`This records the work as finished. Payment stays unpaid until you confirm ${bookingPendingComplete.customerName} has paid, and new requests stay blocked for that customer until then.`}
          confirmLabel="Mark completed"
          cancelLabel="Keep working"
          isBusy={isSaving}
          onConfirm={onConfirmComplete}
          onCancel={onCancelComplete}
        />
      ) : null}

      {bookingPendingCancel ? (
        <ConfirmDialog
          title="Cancel this job?"
          message={`${bookingPendingCancel.customerName}'s request will be offered to the next available provider.`}
          confirmLabel="Cancel job"
          cancelLabel="Keep job"
          isBusy={isSaving}
          onConfirm={onConfirmCancel}
          onCancel={onCancelCancelJob}
        />
      ) : null}
    </>
  )
}