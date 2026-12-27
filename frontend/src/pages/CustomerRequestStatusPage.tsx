import { useMemo, useState } from 'react'
import { Link, useLocation, useParams } from 'react-router-dom'
import { isUnpaidCompleted } from '../api/bookingApi'
import {
  cancelServiceRequest,
  getOwnServiceRequest,
  type MatchedProvider,
  type ServiceRequest,
} from '../api/serviceRequestApi'
import { useAuth } from '../auth/useAuth'
import { BookingRatingCell } from '../components/BookingRatingCell'
import { ConfirmDialog } from '../components/ConfirmDialog'
import { DetailFallback, DetailItem, DetailMessages, DetailPage } from '../components/DetailPage'
import { StatusPill } from '../components/StatusPill'
import {
  formatPreferredSlot,
  formatUtcDateTime,
  isChangeableRequest,
  isExpiredRequest,
} from '../customers/formatServiceRequest'
import { requestFormState, requestStatusOrigin } from '../customers/requestFormOrigin'
import { UNPAID_JOB_MESSAGE } from '../customers/unpaidJob'
import {
  useHasUnpaidCompletedBooking,
  useRefreshUnpaidJobOnChange,
} from '../customers/useHasUnpaidCompletedBooking'
import { DashboardPanel } from '../dashboard/DashboardPanel'
import { toErrorMessage } from '../providers/useActionRunner'
import { formatInr, formatRupees } from '../shared/formatInr'
import { CONFIRMATION_CUTOFF_MINUTES, formatDuration, OFFER_WINDOW_MINUTES } from '../shared/matchingRules'
import { useAsyncData } from '../shared/useAsyncData'

const MATCHING_REFRESH_MS = 15_000
const BACK = { to: '/requests', label: 'My requests' }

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
  const [statusMessage, setStatusMessage] = useState(locationState?.statusMessage ?? '')
  const [cancelError, setCancelError] = useState('')
  const [isConfirmingCancel, setIsConfirmingCancel] = useState(false)
  const [isSaving, setIsSaving] = useState(false)
  const wasRematched = locationState?.wasRematched ?? false
  const parsedRequestId = Number(requestId)
  const isValidId = Number.isInteger(parsedRequestId) && parsedRequestId > 0
  const hasUnpaidJob = useHasUnpaidCompletedBooking()
  const loadRequest = useMemo(
    () => (token && isValidId ? () => getOwnServiceRequest(token, parsedRequestId) : null),
    [isValidId, parsedRequestId, token],
  )
  const { data: request, setData: setRequest, error, isLoading, reload } = useAsyncData(
    loadRequest,
    'Unable to load the request.',
    (current) => (current && needsRefresh(current) ? MATCHING_REFRESH_MS : undefined),
  )
  useRefreshUnpaidJobOnChange(request ? [request] : null)

  if (!token) {
    return null
  }

  if (!isValidId) {
    return <DetailFallback back={BACK} message="The service request was not found." isError />
  }

  if (isLoading) {
    return <DetailFallback back={BACK} message="Loading request..." />
  }

  if (!request) {
    return <DetailFallback back={BACK} message={error || 'The service request was not found.'} isError />
  }

  async function handleCancelRequest() {
    if (!token || !request) {
      return
    }

    setCancelError('')
    setStatusMessage('')
    setIsSaving(true)

    try {
      setRequest(await cancelServiceRequest(token, request.id))
      setStatusMessage('Request cancelled.')
    } catch (caughtError) {
      setCancelError(toErrorMessage(caughtError, 'The request could not be cancelled.'))
      await reload()
    }

    setIsSaving(false)
    setIsConfirmingCancel(false)
  }

  const provider = request.matchedProvider

  return (
    <DetailPage
      back={BACK}
      eyebrow={`Request · ${request.categoryName}`}
      title={request.serviceName}
      status={request.status}
      description={request.description}
      actions={
        <RequestActions
          request={request}
          hasUnpaidJob={hasUnpaidJob}
          isBusy={isSaving}
          onCancel={() => setIsConfirmingCancel(true)}
        />
      }
    >
      <DetailMessages error={cancelError || error} statusMessage={statusMessage} />

      <div className="provider-detail-columns">
        <DashboardPanel title="Overview">
          <dl className="detail-list">
            <DetailItem label="Preferred slot">
              {formatPreferredSlot(request.preferredDate, request.preferredTime)}
            </DetailItem>
            <DetailItem label="Address">{request.address}</DetailItem>
            <DetailItem label="Published price">{formatRupees(request.customerPrice)}</DetailItem>
            <DetailItem label="Requested on">{formatUtcDateTime(request.createdAtUtc)}</DetailItem>
            {provider && request.status !== 'Booked' ? (
              <DetailItem label="Provider">
                <span className="detail-inline">
                  {provider.businessName} <StatusPill status={provider.bookingStatus} />
                </span>
              </DetailItem>
            ) : null}
          </dl>
        </DashboardPanel>

        <DashboardPanel title="Status">
          <RequestStatusDetails request={request} wasRematched={wasRematched} hasUnpaidJob={hasUnpaidJob} />
        </DashboardPanel>
      </div>

      {isConfirmingCancel ? (
        <ConfirmDialog
          title="Cancel this request?"
          message={`${request.serviceName} will be marked cancelled and providers will stop receiving it.`}
          confirmLabel="Cancel request"
          cancelLabel="Keep request"
          isBusy={isSaving}
          onConfirm={() => void handleCancelRequest()}
          onCancel={() => setIsConfirmingCancel(false)}
        />
      ) : null}
    </DetailPage>
  )
}

function RequestActions({
  request,
  hasUnpaidJob,
  isBusy,
  onCancel,
}: {
  request: ServiceRequest
  hasUnpaidJob: boolean
  isBusy: boolean
  onCancel: () => void
}) {
  if (isChangeableRequest(request.status)) {
    return (
      <div className="action-row detail-actions">
        <Link className="primary-link" to={`/requests/${request.id}/edit`}>
          {request.status === 'NoProviderFound' ? 'Change date or time' : 'Edit request'}
        </Link>
        <button type="button" className="secondary-button detail-action-danger" disabled={isBusy} onClick={onCancel}>
          Cancel request
        </button>
      </div>
    )
  }

  if (isExpiredRequest(request.status) && !hasUnpaidJob) {
    return (
      <div className="action-row detail-actions">
        <Link
          className="primary-link"
          to={`/requests/new?copyFrom=${request.id}`}
          state={requestFormState(requestStatusOrigin(request.id))}
        >
          Request again
        </Link>
      </div>
    )
  }

  if (request.status === 'Booked' && request.matchedProvider) {
    return (
      <div className="action-row detail-actions">
        <Link className="primary-link" to={`/bookings/${request.matchedProvider.bookingId}`}>
          Manage this booking
        </Link>
      </div>
    )
  }

  return null
}

function bookedStatusHint(provider: MatchedProvider, price: number): string {
  const { bookingStatus, paymentStatus } = provider

  if (isUnpaidCompleted(bookingStatus, paymentStatus)) {
    return `This job is completed. Pay ₹${formatInr(price)} to the provider offline. New requests stay blocked until the provider marks it paid.`
  }

  if (provider.canRate) {
    return 'This job is completed and the provider has marked payment received. You can rate it from the booking.'
  }

  if (bookingStatus === 'Completed') {
    return provider.customerRatingStars !== null
      ? 'This job is completed, paid, and rated.'
      : 'This job is completed and the provider has marked payment received.'
  }

  if (bookingStatus === 'InProgress') {
    return 'The provider has started this job. Pay the published price after the work is completed.'
  }

  return 'When the provider arrives, share the 4-digit start code from the booking. The code appears 15 minutes before your slot.'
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

  if (request.status === 'Matching') {
    return (
      <>
        <p>
          We are offering your request to verified providers near you, one at a time. Each provider has up to{' '}
          {formatDuration(OFFER_WINDOW_MINUTES)} to respond. This page refreshes on its own.
        </p>
        <p className="field-hint">
          A provider must confirm at least {formatDuration(CONFIRMATION_CUTOFF_MINUTES)} before your slot.
        </p>
      </>
    )
  }

  if (request.status === 'NoProviderFound') {
    return (
      <>
        <p>
          {wasRematched ? 'We tried again for' : 'We tried'} <strong>{slot}</strong>, but no provider is available
          at that time.
        </p>
        <p className="field-hint">
          Try a different date or time; saving the request starts matching again. If the slot passes first, the
          request expires.
        </p>
      </>
    )
  }

  if (isExpiredRequest(request.status)) {
    const missedStart = request.matchedProvider?.bookingStatus === 'Cancelled'
    return (
      <>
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
        ) : null}
      </>
    )
  }

  if (request.status === 'Booked' && request.matchedProvider) {
    const provider = request.matchedProvider
    return (
      <>
        <dl className="detail-list">
          <DetailItem label="Provider">{provider.businessName}</DetailItem>
          <DetailItem label="Job">
            <StatusPill status={provider.bookingStatus} />
          </DetailItem>
          {provider.bookingStatus === 'Completed' && provider.paymentStatus ? (
            <DetailItem label="Payment">
              <StatusPill status={provider.paymentStatus} />
            </DetailItem>
          ) : null}
          {provider.customerRatingStars !== null ? (
            <DetailItem label="Rating">
              <BookingRatingCell
                stars={provider.customerRatingStars}
                comment={provider.customerRatingComment}
                showFullComment
              />
            </DetailItem>
          ) : null}
        </dl>
        {provider.reasons.length > 0 ? (
          <div className="dashboard-subsection">
            <h3>Why we matched you</h3>
            <ul className="reason-list">
              {provider.reasons.map((reason) => (
                <li key={reason}>{reason}</li>
              ))}
            </ul>
          </div>
        ) : null}
        <p className="field-hint">{bookedStatusHint(provider, request.customerPrice)}</p>
      </>
    )
  }

  return (
    <p>{isChangeableRequest(request.status) ? 'This request can still be changed.' : 'This request is closed.'}</p>
  )
}
