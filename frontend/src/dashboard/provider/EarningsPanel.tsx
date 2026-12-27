import { Link } from 'react-router-dom'
import type { Booking } from '../../api/bookingApi'
import { formatRupees } from '../../shared/formatInr'
import { COMMISSION_PERCENT } from '../../shared/rateCard'
import { DashboardPanel } from '../DashboardPanel'

const VISIBLE_UNPAID_JOBS = 3

interface EarningsPanelProps {
  earnings: number
  completedCount: number
  unpaidJobs: Booking[]
}

export function EarningsPanel({ earnings, completedCount, unpaidJobs }: EarningsPanelProps) {
  return (
    <DashboardPanel title="Earnings this month">
      <p className="dashboard-figure">{formatRupees(earnings)}</p>
      <p className="field-hint">
        Take-home from {completedCount} completed {completedCount === 1 ? 'job' : 'jobs'} after the{' '}
        {COMMISSION_PERCENT}% commission.
      </p>
      {unpaidJobs.length > 0 ? (
        <div className="dashboard-subsection">
          <div className="booking-details-heading">
            <h3>Waiting for payment ({unpaidJobs.length})</h3>
            <Link className="dashboard-panel-link" to="/jobs">
              Record payment
            </Link>
          </div>
          <ul className="dashboard-list">
            {unpaidJobs.slice(0, VISIBLE_UNPAID_JOBS).map((job) => (
              <li key={job.id}>
                <div>
                  <strong>{job.serviceName}</strong>
                  <p className="field-hint">{job.customerName}</p>
                </div>
                <strong>{formatRupees(job.price)}</strong>
              </li>
            ))}
          </ul>
        </div>
      ) : null}
    </DashboardPanel>
  )
}
