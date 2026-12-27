import { useMemo } from 'react'
import { Link, useParams } from 'react-router-dom'
import { ADMIN_REQUESTS_ORIGIN, useAdminDetailOrigin } from '../admin/adminDetailOrigin'
import { getAdminRequest, type AdminBooking } from '../api/adminDirectoryApi'
import { useAuth } from '../auth/useAuth'
import { DetailFallback, DetailItem, DetailPage } from '../components/DetailPage'
import { StatusPill } from '../components/StatusPill'
import { formatLocalDateTime, formatPreferredSlot, formatUtcDateTime } from '../customers/formatServiceRequest'
import { DashboardEmpty, DashboardPanel } from '../dashboard/DashboardPanel'
import { formatRupees } from '../shared/formatInr'
import { useAsyncData } from '../shared/useAsyncData'

export function AdminRequestDetailPage() {
  const { token } = useAuth()
  const { requestId } = useParams()
  const back = useAdminDetailOrigin(ADMIN_REQUESTS_ORIGIN)
  const parsedId = Number(requestId)
  const isValidId = Number.isInteger(parsedId) && parsedId > 0
  const loadRequest = useMemo(
    () => (token && isValidId ? () => getAdminRequest(token, parsedId) : null),
    [isValidId, parsedId, token],
  )
  const { data: detail, error, isLoading } = useAsyncData(loadRequest, 'Unable to load the request.')

  if (!token) {
    return null
  }

  if (isValidId && isLoading) {
    return <DetailFallback back={back} message="Loading request..." />
  }

  if (!detail) {
    return <DetailFallback back={back} message={error || 'The service request was not found.'} isError />
  }

  const { request, matchedBookingId, bookings } = detail
  const matched = bookings.find((booking) => booking.id === matchedBookingId)
  const earlier = bookings.filter((booking) => booking.id !== matchedBookingId)

  return (
    <DetailPage
      back={back}
      eyebrow={`Request · ${request.categoryName}`}
      title={request.serviceName}
      status={request.status}
      description={request.description}
      actions={
        matched ? (
          <div className="action-row detail-actions">
            <Link className="primary-link" to={`/admin/bookings/${matched.id}`}>
              View booking
            </Link>
          </div>
        ) : null
      }
    >
      <div className="provider-detail-columns">
        <DashboardPanel title="Overview">
          <dl className="detail-list">
            <DetailItem label="Customer">{request.customerName}</DetailItem>
            <DetailItem label="Preferred slot">
              {formatPreferredSlot(request.preferredDate, request.preferredTime)}
            </DetailItem>
            <DetailItem label="Address">{request.address}</DetailItem>
            <DetailItem label="Published price">{formatRupees(request.customerPrice)}</DetailItem>
            <DetailItem label="Requested on">{formatUtcDateTime(request.createdAtUtc)}</DetailItem>
          </dl>
        </DashboardPanel>

        <DashboardPanel title="Matching">
          {matched ? (
            <dl className="detail-list">
              <DetailItem label="Provider">
                <Link to={`/providers/${matched.providerProfileId}`}>{matched.providerBusinessName}</Link>
              </DetailItem>
              <DetailItem label="Job">
                <StatusPill status={matched.status} />
              </DetailItem>
              <DetailItem label="Payment">
                {matched.paymentStatus ? <StatusPill status={matched.paymentStatus} /> : <span className="field-hint">—</span>}
              </DetailItem>
            </dl>
          ) : (
            <DashboardEmpty>No provider is matched to this request.</DashboardEmpty>
          )}
          {earlier.length > 0 ? (
            <div className="dashboard-subsection">
              <h3>Earlier bookings</h3>
              <ul className="related-bookings">
                {earlier.map((booking) => (
                  <EarlierBooking key={booking.id} booking={booking} />
                ))}
              </ul>
            </div>
          ) : null}
        </DashboardPanel>
      </div>
    </DetailPage>
  )
}

function EarlierBooking({ booking }: { booking: AdminBooking }) {
  return (
    <li>
      <div>
        <Link to={`/admin/bookings/${booking.id}`}>{booking.providerBusinessName}</Link>
        <span className="field-hint">
          {booking.serviceName} · {formatLocalDateTime(booking.slotStart)}
        </span>
      </div>
      <StatusPill status={booking.status} />
    </li>
  )
}
