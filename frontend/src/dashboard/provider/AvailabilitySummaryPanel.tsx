import { Link } from 'react-router-dom'
import { formatLocalDateTime } from '../../customers/formatServiceRequest'
import { getProfileSectionPath } from '../../providers/providerSetup'
import { MIDNIGHT, type DayRange } from '../../providers/weekSchedule'
import { DashboardEmpty, DashboardError, DashboardPanel } from '../DashboardPanel'
import type { AvailabilitySummary } from './providerDashboardSummary'

interface AvailabilitySummaryPanelProps {
  summary: AvailabilitySummary | null
  error: string
}

export function AvailabilitySummaryPanel({ summary, error }: AvailabilitySummaryPanelProps) {
  return (
    <DashboardPanel title="Availability" link={{ to: '/availability/weekly', label: 'Edit hours' }}>
      <DashboardError message={error} />
      {!summary && !error ? <DashboardEmpty>Loading availability...</DashboardEmpty> : null}
      {summary ? (
        <>
          {summary.blocker ? <AvailabilityWarning blocker={summary.blocker} /> : null}
          <dl className="booking-details-list">
            <div>
              <dt>Today</dt>
              <dd>
                {summary.todayHours.length > 0
                  ? summary.todayHours.map(formatRange).join(', ')
                  : 'No working hours'}
              </dd>
            </div>
            <div>
              <dt>Next time off</dt>
              <dd>
                {summary.nextTimeOff
                  ? `${formatLocalDateTime(summary.nextTimeOff.startsAt)} to ${formatLocalDateTime(summary.nextTimeOff.endsAt)}`
                  : 'None scheduled'}
              </dd>
            </div>
          </dl>
          <Link className="dashboard-panel-link" to="/availability/time-off">
            Manage time off
          </Link>
        </>
      ) : null}
    </DashboardPanel>
  )
}

function formatRange(range: DayRange): string {
  return `${range.start} – ${range.end === MIDNIGHT ? 'midnight' : range.end}`
}

function AvailabilityWarning({ blocker }: { blocker: NonNullable<AvailabilitySummary['blocker']> }) {
  return (
    <p className="dashboard-alert dashboard-alert-warning" role="status">
      {blocker === 'paused' ? (
        <span>
          You are not receiving requests because new work is paused.{' '}
          <Link to={getProfileSectionPath('location')}>Turn availability on</Link>
        </span>
      ) : (
        <span>
          You will not receive requests until you set your working hours.{' '}
          <Link to="/availability/weekly">Set working hours</Link>
        </span>
      )}
    </p>
  )
}
