import { useMemo } from 'react'
import { Link, useLocation, useParams } from 'react-router-dom'
import { isUnpaidCompleted } from '../api/bookingApi'
import { getOwnServiceRequest, type MatchedProvider, type ServiceRequest } from '../api/serviceRequestApi'
import { useAuth } from '../auth/useAuth'
import { BookingRatingCell } from '../components/BookingRatingCell'
import { StatusPill } from '../components/StatusPill'
import { formatPreferredSlot, isChangeableRequest, isExpiredRequest } from '../customers/formatServiceRequest'
import { requestFormState, requestStatusOrigin } from '../customers/requestFormOrigin'
import { UNPAID_JOB_MESSAGE } from '../customers/unpaidJob'
import {
  useHasUnpaidCompletedBooking,
  useRefreshUnpaidJobOnChange,
} from '../customers/useHasUnpaidCompletedBooking'
import { formatInr } from '../shared/formatInr'
import { CONFIRMATION_CUTOFF_MINUTES, formatDuration, OFFER_WINDOW_MINUTES } from '../shared/matchingRules'
import { useAsyncData } from '../shared/useAsyncData'

const MATCHING_REFRESH_MS = 15_000

function needsRefresh(request: ServiceRequest): boolean {
  if (request.status === 'Matching') {
    return true
  }

  const provider = request.matchedProvider
  return (
    request.status === 'Booked' &&
    provider !== null &&
    (provider.bookingStatus === 'Accepted' ||
      provider.bookingStatus === 'InProgress' ||
      isUnpaidCompleted(provider.bookingStatus, provider.paymentStatus))
  )
}

export function CustomerRequestStatusPage() {
  const { token } = useAuth()
  const { requestId } = useParams()
  const location = useLocation()
  const locationState = location.state as { statusMessage?: string; wasRematched?: boolean } | null
  const statusMessage = locationState?.statusMessage ?? ''
  const wasRematched = locationState?.wasRematched ?? false
  const parsedRequestId = Number(requestId)
  const isValidId = Number.isInteger(parsedRequestId) && parsedRequestId > 0
  const hasUnpaidJob = useHasUnpaidCompletedBooking()
  const loadRequest = useMemo(
    () => (token && isValidId ? () => getOwnServiceRequest(token, parsedRequestId) : null),
    [isValidId, parsedRequestId, token],
  )
  const { data: request, error, isLoading } = useAsyncData(
    loadRequest,
    'Unable to load the request.',
    (current) => (current && needsRefresh(current) ? MATCHING_REFRESH_MS : undefined),
  )
  useRefreshUnpaidJobOnChange(request ? [request] : null)

  if (!token) {
    return null
  }

  if (!isValidId) {
    return (
      <section className="workspace-card">
        <p className="form-error" role="alert">
          The service request was not found.
        </p>
      </section>
    )
  }

  if (isLoading) {
    return (
      <section className="workspace-card">
        <p>Loading request...</p>
      </section>
    )
  }

  return (
    <div className="workspace-page">
      <section className="workspace-hero">
        <div>
          <h1>Request status</h1>
          {request ? (
            <p>
              {request.categoryName} · {request.serviceName} at {request.address} ·{' '}
              {formatPreferredSlot(request.preferredDate, request.preferredTime)}
            </p>
          ) : null}
        </div>
        <Link className="secondary-link" to="/requests">
          Back to my requests
        </Link>
      </section>

      <section className="workspace-card">
        {statusMessage ? <p className="status-message">{statusMessage}</p> : null}
        {error ? <p className="form-error" role="alert">{error}</p> : null}
        {request ? (
          <RequestStatusDetails request={request} wasRematched={wasRematched} hasUnpaidJob={hasUnpaidJob} />
        ) : null}
      </section>
    </div>
  )
}

function bookedStatusHint(provider: MatchedProvider, price: number): string {
  const { bookingStatus, paymentStatus } = provider

  if (isUnpaidCompleted(bookingStatus, paymentStatus)) {
    return `This job is completed. Pay ₹${formatInr(price)} to the provider offline. New requests stay blocked until the provider marks it paid.`
  }

  if (provider.canRate) {
    return 'This job is completed and the provider has marked payment received. You can rate it from My bookings.'
  }

  if (bookingStatus === 'Completed') {
    return provider.customerRatingStars !== null
      ? 'This job is completed, paid, and rated.'
      : 'This job is completed and the provider has marked payment received.'
  }

  if (bookingStatus === 'InProgress') {
    return 'The provider has started this job. Pay the published price after the work is completed.'
  }

  return 'When the provider arrives, share the 4-digit start code from My bookings. The code appears 15 minutes before your slot.'
}

function RequestStatusDetails({
  request,
  wasRematched,
  hasUnpaidJob,
}: {
  request: ServiceRequest
  wasRematched: boolean
  hasUnpaidJob: boolean
}) {
  const slot = formatPreferredSlot(request.preferredDate, request.preferredTime)
  const heading = (
    <div className="section-heading">
      <h2>{request.serviceName}</h2>
      <StatusPill status={request.status} />
    </div>
  )

  if (request.status === 'Matching') {
    return (
      <>
        {heading}
        <p>
          We are offering your request to verified providers near you, one at a time. Each provider has up to{' '}
          {formatDuration(OFFER_WINDOW_MINUTES)} to respond. This page refreshes on its own.
        </p>
        <p className="field-hint">
          A provider must confirm at least {formatDuration(CONFIRMATION_CUTOFF_MINUTES)} before your slot. Published
          price ₹
          {formatInr(request.customerPrice)}.
        </p>
        <Link to={`/requests/${request.id}/edit`}>Edit request</Link>
      </>
    )
  }

  if (request.status === 'NoProviderFound') {
    return (
      <>
        {heading}
        <p>
          {wasRematched ? 'We tried again for' : 'We tried'} <strong>{slot}</strong>, but no provider is available
          at that time.
        </p>
        <p className="field-hint">
          Try a different date or time; saving the request starts matching again. If the slot passes first, the
          request expires.
        </p>
        <Link className="primary-link" to={`/requests/${request.id}/edit`}>
          Change date or time
        </Link>
      </>
    )
  }

  if (isExpiredRequest(request.status)) {
    const missedStart = request.matchedProvider?.bookingStatus === 'Cancelled'
    return (
      <>
        {heading}
        <p>
          {missedStart ? (
            <>
              The start window for <strong>{slot}</strong> closed before the job began, so this request expired
              and can no longer be changed.
            </>
          ) : (
            <>
              The slot on <strong>{slot}</strong> passed before any provider could confirm, so this request has
              expired and can no longer be changed.
            </>
          )}
        </p>
        {hasUnpaidJob ? (
          <p className="form-error" role="status">
            {UNPAID_JOB_MESSAGE} <Link to="/bookings">Open my bookings</Link>
          </p>
        ) : (
          <Link
            className="primary-link"
            to={`/requests/new?copyFrom=${request.id}`}
            state={requestFormState(requestStatusOrigin(request.id))}
          >
            Request again
          </Link>
        )}
      </>
    )
  }

  if (request.status === 'Booked' && request.matchedProvider) {
    const provider = request.matchedProvider
    return (
      <>
        {heading}
        <p>
          <strong>{provider.businessName}</strong> accepted your request ·{' '}
          <StatusPill status={provider.bookingStatus} />
        </p>
        <p>Why we matched you: {provider.reasons.join(' · ')}</p>
        <p className="field-hint">Published price ₹{formatInr(request.customerPrice)}.</p>
        {provider.bookingStatus === 'Completed' && provider.paymentStatus ? (
          <p>
            Payment: <StatusPill status={provider.paymentStatus} />
          </p>
        ) : null}
        {provider.customerRatingStars !== null ? (
          <BookingRatingCell stars={provider.customerRatingStars} comment={provider.customerRatingComment} />
        ) : null}
        <p className="field-hint">{bookedStatusHint(provider, request.customerPrice)}</p>
        <Link to="/bookings">Manage this booking</Link>
      </>
    )
  }

  return (
    <>
      {heading}
      <p>
        {isChangeableRequest(request.status)
          ? 'This request can still be changed.'
          : 'This request is closed.'}
      </p>
    </>
  )
}
