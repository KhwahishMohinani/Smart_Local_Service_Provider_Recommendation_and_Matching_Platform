import { useMemo, useState } from 'react'
import { cancelOwnBooking, getOwnBookings, type Booking } from '../api/bookingApi'
import { useAuth } from '../auth/useAuth'
import { ConfirmDialog } from '../components/ConfirmDialog'
import { DataTable, type DataTableColumn } from '../components/DataTable'
import { StatusPill } from '../components/StatusPill'
import { formatLocalDateTime } from '../customers/formatServiceRequest'
import { formatInr } from '../shared/formatInr'
import { useAsyncData } from '../shared/useAsyncData'

export function CustomerBookingsPage() {
  const { token } = useAuth()
  const loadBookings = useMemo(() => (token ? () => getOwnBookings(token) : null), [token])
  const {
    data: bookings,
    setData: setBookings,
    error: loadError,
    isLoading,
    reload,
  } = useAsyncData(loadBookings, 'Unable to load your bookings.')
  const [bookingPendingCancel, setBookingPendingCancel] = useState<Booking | null>(null)
  const [error, setError] = useState('')
  const [statusMessage, setStatusMessage] = useState('')
  const [isSaving, setIsSaving] = useState(false)

  if (!token) {
    return null
  }

  async function handleCancelBooking() {
    if (!token || !bookingPendingCancel) {
      return
    }

    setError('')
    setStatusMessage('')
    setIsSaving(true)

    try {
      const updated = await cancelOwnBooking(token, bookingPendingCancel.id)
      setBookings((current) => current?.map((item) => (item.id === updated.id ? updated : item)) ?? null)
      setStatusMessage('Booking cancelled.')
    } catch (cancelError) {
      setError(cancelError instanceof Error ? cancelError.message : 'The booking could not be cancelled.')
    }

    await reload()
    setIsSaving(false)
    setBookingPendingCancel(null)
  }

  const columns: DataTableColumn<Booking>[] = [
    {
      key: 'service',
      header: 'Service',
      render: (booking) => (
        <div>
          <strong>
            {booking.categoryName} · {booking.serviceName}
          </strong>
          <p className="field-hint">{booking.address}</p>
        </div>
      ),
    },
    {
      key: 'provider',
      header: 'Provider',
      render: (booking) => (
        <div>
          <strong>{booking.providerBusinessName}</strong>
          <p className="field-hint">{booking.matchReasons.join(' · ')}</p>
        </div>
      ),
    },
    { key: 'slot', header: 'Slot', render: (booking) => formatLocalDateTime(booking.slotStart) },
    { key: 'price', header: 'Price', align: 'right', render: (booking) => `₹${formatInr(booking.price)}` },
    { key: 'status', header: 'Status', render: (booking) => <StatusPill status={booking.status} /> },
  ]

  if (isLoading) {
    return (
      <section className="workspace-card">
        <p>Loading bookings...</p>
      </section>
    )
  }

  return (
    <div className="workspace-page">
      <section className="workspace-hero">
        <div>
          <p className="eyebrow">Customer</p>
          <h1>My bookings</h1>
          <p>Providers who accepted your requests. You can cancel a booking until the provider starts the job.</p>
        </div>
      </section>

      <section className="workspace-card">
        {bookings ? (
          <DataTable
            columns={columns}
            rows={bookings}
            getRowId={(booking) => booking.id}
            emptyMessage="No provider has accepted one of your requests yet."
            actionsLabel={(booking) => `Actions for ${booking.serviceName}`}
            getRowActions={(booking) =>
              booking.status === 'Accepted'
                ? [
                    {
                      id: 'cancel',
                      label: 'Cancel booking',
                      tone: 'danger',
                      onSelect: () => setBookingPendingCancel(booking),
                    },
                  ]
                : []
            }
          />
        ) : null}
        {loadError ? <p className="form-error" role="alert">{loadError}</p> : null}
        {error ? <p className="form-error" role="alert">{error}</p> : null}
        {statusMessage ? <p className="status-message">{statusMessage}</p> : null}
      </section>

      {bookingPendingCancel ? (
        <ConfirmDialog
          title="Cancel this booking?"
          message={`${bookingPendingCancel.providerBusinessName} will be told the job is off, and the request will be closed.`}
          confirmLabel="Cancel booking"
          cancelLabel="Keep booking"
          isBusy={isSaving}
          onConfirm={() => void handleCancelBooking()}
          onCancel={() => setBookingPendingCancel(null)}
        />
      ) : null}
    </div>
  )
}
