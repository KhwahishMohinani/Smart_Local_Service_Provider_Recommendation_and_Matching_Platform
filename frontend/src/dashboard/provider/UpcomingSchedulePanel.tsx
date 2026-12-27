import { describeDay, formatTime } from '../dashboardDates'
import { DashboardEmpty, DashboardPanel } from '../DashboardPanel'
import type { ScheduleDay } from './providerDashboardSummary'

export function UpcomingSchedulePanel({ schedule, today }: { schedule: ScheduleDay[]; today: Date }) {
  return (
    <DashboardPanel title="Upcoming schedule" link={{ to: '/jobs', label: 'View all' }}>
      {schedule.length === 0 ? <DashboardEmpty>No jobs are scheduled yet.</DashboardEmpty> : null}
      {schedule.map((day) => (
        <div key={day.dateKey} className="schedule-day">
          <h3>{describeDay(day.dateKey, today)}</h3>
          <ul className="dashboard-list">
            {day.jobs.map((job) => (
              <li key={job.id}>
                <div>
                  <strong>{job.serviceName}</strong>
                  <p className="field-hint">
                    {job.customerName} · {job.address}
                  </p>
                </div>
                <span className="schedule-time">{formatTime(job.slotStart)}</span>
              </li>
            ))}
          </ul>
        </div>
      ))}
    </DashboardPanel>
  )
}
