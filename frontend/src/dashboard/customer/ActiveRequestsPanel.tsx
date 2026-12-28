import { Link } from 'react-router-dom'
import type { ServiceRequest } from '../../api/serviceRequestApi'
import { StatusPill } from '../../components/StatusPill'
import { formatPreferredSlot } from '../../customers/formatServiceRequest'
import { DashboardEmpty, DashboardPanel } from '../DashboardPanel'

const VISIBLE_REQUESTS = 4

export function ActiveRequestsPanel({ requests }: { requests: ServiceRequest[] }) {
  return (
    <DashboardPanel title="Active requests" link={{ to: '/requests', label: 'View all' }}>
      {requests.length === 0 ? (
        <DashboardEmpty>You have no requests waiting for a provider.</DashboardEmpty>
      ) : (
        <ul className="dashboard-list">
          {requests.slice(0, VISIBLE_REQUESTS).map((request) => (
            <li key={request.id} className="dashboard-list-stacked">
              <div className="booking-details-heading">
                <div>
                  <strong>{request.serviceName}</strong>
                  <p className="field-hint">{formatPreferredSlot(request.preferredDate, request.preferredTime)}</p>
                </div>
                <StatusPill status={request.status} />
              </div>
              <div className="dashboard-list-actions">
                <Link to={`/requests/${request.id}`}>View status</Link>
                {request.status === 'NoProviderFound' ? (
                  <Link to={`/requests/${request.id}/edit`}>Edit request</Link>
                ) : null}
              </div>
            </li>
          ))}
        </ul>
      )}
    </DashboardPanel>
  )
}
