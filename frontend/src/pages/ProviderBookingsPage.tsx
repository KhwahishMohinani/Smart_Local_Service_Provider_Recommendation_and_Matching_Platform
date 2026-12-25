import { useEffect, useState } from 'react'
import { getProviderBookings, updateProviderBookingStatus, type Booking } from '../api/bookingApi'
import { useAuth } from '../auth/useAuth'
import { ConfirmDialog } from '../components/ConfirmDialog'
import { DataTable, type DataTableColumn } from '../components/DataTable'
import type { RowAction } from '../components/RowActionsMenu'
import { StatusPill } from '../components/StatusPill'
import { formatLocalDateTime } from '../customers/formatServiceRequest'
import { formatInr } from '../shared/formatInr'

export function ProviderBookingsPage() {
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
        const loadedBookings = await getProviderBookings(token)
        if (isMounted) {
          setBookings(loadedBookings)
        }
      } catch (loadError) {
        if (isMounted) {
          setError(loadError instanceof Error ? loadError.message : 'Unable to load your jobs.')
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

  async function changeStatus(booking: Booking, status: string, message: string) {
    if (!token) {
      return
    }

    setError('')
    setStatusMessage('')
    setIsSaving(true)

    try {
      await updateProviderBookingStatus(token, booking.id, status)
      setBookings(await getProviderBookings(token))
      setStatusMessage(message)
    } catch (updateError) {
      setError(updateError instanceof Error ? updateError.message : 'The job could not be updated.')
    } finally {
      setIsSaving(false)
      setBookingPendingCancel(null)
    }
  }

  function getActions(booking: Booking): RowAction[] {
    if (booking.status === 'Accepted') {
      return [
        {
          id: 'start',
          label: 'Start job',
          onSelect: () => void changeStatus(booking, 'InProgress', 'Job started.'),
        },
        {
          id: 'cancel',
          label: 'Cancel job',
          tone: 'danger',
          onSelect: () => setBookingPendingCancel(booking),
        },
      ]
    }

    if (booking.status === 'InProgress') {
      return [
        {
          id: 'complete',
          label: 'Mark completed',
          onSelect: () => void changeStatus(booking, 'Completed', 'Job marked completed.'),
        },
      ]
    }

    return []
  }

  const columns: DataTableColumn<Booking>[] = [
    {
      key: 'service',
      header: 'Job',
      render: (booking) => (
        <div>
          <strong>
            {booking.categoryName} · {booking.serviceName}
          </strong>
          <p className="field-hint">{booking.description}</p>
        </div>
      ),
    },
    {
      key: 'customer',
      header: 'Customer',
      render: (booking) => (
        <div>
          <strong>{booking.customerName}</strong>
          <p className="field-hint">{booking.address}</p>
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
        <p>Loading jobs...</p>
      </section>
    )
  }

  return (
    <div className="workspace-page">
      <section className="workspace-hero">
        <div>
          <p className="eyebrow">Provider</p>
          <h1>My jobs</h1>
          <p>Bookings you accepted. Start a job when you arrive and mark it completed when you finish.</p>
        </div>
      </section>

      <section className="workspace-card">
        <DataTable
          columns={columns}
          rows={bookings}
          getRowId={(booking) => booking.id}
          emptyMessage="You have not accepted any requests yet."
          actionsLabel={(booking) => `Actions for ${booking.serviceName}`}
          getRowActions={getActions}
        />
        {error ? <p className="form-error" role="alert">{error}</p> : null}
        {statusMessage ? <p className="status-message">{statusMessage}</p> : null}
      </section>

      {bookingPendingCancel ? (
        <ConfirmDialog
          title="Cancel this job?"
          message={`${bookingPendingCancel.customerName}'s request will be offered to the next available provider.`}
          confirmLabel="Cancel job"
          cancelLabel="Keep job"
          isBusy={isSaving}
          onConfirm={() => void changeStatus(bookingPendingCancel, 'Cancelled', 'Job cancelled.')}
          onCancel={() => setBookingPendingCancel(null)}
        />
      ) : null}
    </div>
  )
}
