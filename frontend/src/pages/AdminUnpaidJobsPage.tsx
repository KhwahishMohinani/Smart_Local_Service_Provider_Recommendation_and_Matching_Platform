import { useEffect, useState } from 'react'
import { ADMIN_UNPAID_ORIGIN, adminDetailState } from '../admin/adminDetailOrigin'
import { getAdminUnpaidBookings, markAdminBookingPaid, type Booking } from '../api/bookingApi'
import { useAuth } from '../auth/useAuth'
import { ConfirmDialog } from '../components/ConfirmDialog'
import type { DataTableColumn } from '../components/DataTable'
import { bookingFilters } from '../components/filters/bookingFilters'
import { FilteredDataTable } from '../components/filters/FilteredDataTable'
import type { RowFilter } from '../components/filters/tableFilters'
import { SlotCell } from '../components/SlotCell'
import { StatusPill } from '../components/StatusPill'
import { formatInr } from '../shared/formatInr'

const UNPAID_JOB_FILTERS: RowFilter<Booking>[] = [
  bookingFilters.service,
  bookingFilters.customer,
  bookingFilters.provider,
  bookingFilters.address,
  bookingFilters.slot,
]

export function AdminUnpaidJobsPage() {
  const { token } = useAuth()
  const [bookings, setBookings] = useState<Booking[]>([])
  const [bookingPendingPaid, setBookingPendingPaid] = useState<Booking | null>(null)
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
        const loadedBookings = await getAdminUnpaidBookings(token)
        if (isMounted) {
          setBookings(loadedBookings)
          setError('')
        }
      } catch (loadError) {
        if (isMounted) {
          setError(loadError instanceof Error ? loadError.message : 'Unable to load unpaid jobs.')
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

  async function handleMarkPaid() {
    if (!token || !bookingPendingPaid) {
      return
    }

    setError('')
    setStatusMessage('')
    setIsSaving(true)

    try {
      await markAdminBookingPaid(token, bookingPendingPaid.id)
      setBookings(await getAdminUnpaidBookings(token))
      setStatusMessage('Payment marked as received. The customer can send a new request.')
      setBookingPendingPaid(null)
    } catch (paidError) {
      setError(paidError instanceof Error ? paidError.message : 'Payment could not be recorded.')
      setBookingPendingPaid(null)
    } finally {
      setIsSaving(false)
    }
  }

  const columns: DataTableColumn<Booking>[] = [
    {
      key: 'service',
      header: 'Job',
      render: (booking) => `${booking.categoryName} · ${booking.serviceName}`,
    },
    { key: 'customer', header: 'Customer', render: (booking) => booking.customerName },
    { key: 'provider', header: 'Provider', render: (booking) => booking.providerBusinessName },
    { key: 'slot', header: 'Slot', render: (booking) => <SlotCell value={booking.slotStart} /> },
    { key: 'price', header: 'Price', align: 'right', render: (booking) => `₹${formatInr(booking.price)}` },
    {
      key: 'payment',
      header: 'Payment',
      render: (booking) => (booking.paymentStatus ? <StatusPill status={booking.paymentStatus} /> : '—'),
    },
  ]

  if (isLoading) {
    return (
      <section className="workspace-card">
        <p>Loading unpaid jobs...</p>
      </section>
    )
  }

  return (
    <div className="workspace-page">
      <section className="workspace-hero">
        <div>
          <h1>Unpaid jobs</h1>
          <p>
            Completed jobs stay unpaid until the provider records offline payment. If a customer is blocked,
            confirm the payment was received and mark the job paid.
          </p>
        </div>
      </section>

      <section className="workspace-card">
        <FilteredDataTable
          filters={UNPAID_JOB_FILTERS}
          columns={columns}
          rows={bookings}
          getRowId={(booking) => booking.id}
          getRowHref={(booking) => `/admin/bookings/${booking.id}`}
          rowLinkState={adminDetailState(ADMIN_UNPAID_ORIGIN)}
          emptyMessage="No completed jobs are waiting for payment."
          actionsLabel={(booking) => `Actions for ${booking.serviceName}`}
          getRowActions={(booking) => [
            {
              id: 'paid',
              label: 'Mark paid',
              onSelect: () => setBookingPendingPaid(booking),
            },
          ]}
        />
        {error ? <p className="form-error" role="alert">{error}</p> : null}
        {statusMessage ? <p className="status-message">{statusMessage}</p> : null}
      </section>

      {bookingPendingPaid ? (
        <ConfirmDialog
          title="Mark this job paid?"
          message={`Confirm ₹${formatInr(bookingPendingPaid.price)} was received for ${bookingPendingPaid.customerName}'s ${bookingPendingPaid.serviceName} job.`}
          confirmLabel="Mark paid"
          cancelLabel="Not yet"
          isBusy={isSaving}
          onConfirm={() => void handleMarkPaid()}
          onCancel={() => setBookingPendingPaid(null)}
        />
      ) : null}
    </div>
  )
}
