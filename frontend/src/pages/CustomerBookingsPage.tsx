import { useEffect, useState } from 'react'
import { cancelOwnBooking, getOwnBookings, type Booking } from '../api/bookingApi'
import { useAuth } from '../auth/useAuth'
import { ConfirmDialog } from '../components/ConfirmDialog'
import { DataTable, type DataTableColumn } from '../components/DataTable'
import { StatusPill } from '../components/StatusPill'
import { formatLocalDateTime } from '../customers/formatServiceRequest'
import { formatInr } from '../shared/formatInr'

export function CustomerBookingsPage() {
  const { token } = useAuth()
  const [bookings, setBookings] = useState<Booking[]>([])
  const [bookingPendingCancel, setBookingPendingCancel] = useState<Booking | null>(null)
  const [error, setError] = useState('')
  const [statusMessage, setStatusMessage] = useState('')
  const [isLoading, setIsLoading] = useState(true)
  const [isSaving, setIsSaving] = useState(false)

  useEffect(() => {
    if (!token) {
      return
    }

    let isMounted = true

    async function loadBookings() {
      if (!token) {
        return
      }

      try {
        const loadedBookings = await getOwnBookings(token)
        if (isMounted) {
          setBookings(loadedBookings)
        }
      } catch (loadError) {
        if (isMounted) {
          setError(loadError instanceof Error ? loadError.message : 'Unable to load your bookings.')
        }
      } finally {
        if (isMounted) {
          setIsLoading(false)
        }
      }
    }

    void loadBookings()
    return () => {
      isMounted = false
    }
  }, [token])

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
      await cancelOwnBooking(token, bookingPendingCancel.id)
      setBookings(await getOwnBookings(token))
      setStatusMessage('Booking cancelled.')
      setBookingPendingCancel(null)
    } catch (cancelError) {
      setError(cancelError instanceof Error ? cancelError.message : 'The booking could not be cancelled.')
      setBookingPendingCancel(null)
    } finally {
      setIsSaving(false)
    }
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
