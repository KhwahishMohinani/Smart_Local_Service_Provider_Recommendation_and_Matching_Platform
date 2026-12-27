import { Link } from 'react-router-dom'
import type { PendingProvider } from '../../api/adminDashboardApi'
import { StatusPill } from '../../components/StatusPill'
import { formatReviewDate } from '../../providers/providerReview'
import { DashboardEmpty, DashboardPanel } from '../DashboardPanel'

interface NeedsAttentionPanelProps {
  pendingProviders: PendingProvider[]
  pendingVerifications: number
  unpaidJobs: number
}

export function NeedsAttentionPanel({ pendingProviders, pendingVerifications, unpaidJobs }: NeedsAttentionPanelProps) {
  const hiddenProviders = pendingVerifications - pendingProviders.length
  const isAllClear = pendingVerifications === 0 && unpaidJobs === 0

  return (
    <DashboardPanel title="Needs attention">
      {isAllClear ? (
        <DashboardEmpty>Nothing needs your attention right now.</DashboardEmpty>
      ) : (
        <ul className="dashboard-list">
          {pendingProviders.map((provider) => (
            <li key={provider.id}>
              <div>
                <strong>{provider.businessName}</strong>
                <p className="field-hint">{provider.address}</p>
                {provider.submittedAtUtc ? (
                  <p className="field-hint">Submitted {formatReviewDate(provider.submittedAtUtc)}</p>
                ) : null}
              </div>
              <div className="dashboard-list-actions">
                {provider.isResubmission ? (
                  <span className="status-pill status-pill-pending">Resubmitted</span>
                ) : (
                  <StatusPill status="PendingVerification" />
                )}
                <Link to={`/providers/${provider.id}`}>Review</Link>
              </div>
            </li>
          ))}
          {hiddenProviders > 0 ? (
            <li>
              <Link to="/providers">View all {pendingVerifications} pending providers</Link>
            </li>
          ) : null}
          {unpaidJobs > 0 ? (
            <li>
              <div>
                <strong>
                  {unpaidJobs} unpaid {unpaidJobs === 1 ? 'job' : 'jobs'}
                </strong>
                <p className="field-hint">Completed work that has not been marked paid.</p>
              </div>
              <Link to="/unpaid-jobs">Open unpaid jobs</Link>
            </li>
          ) : null}
        </ul>
      )}
    </DashboardPanel>
  )
}
