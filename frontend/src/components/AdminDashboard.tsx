import { Briefcase, CalendarCheck, FileClock, Users } from 'lucide-react'
import { useCallback, useState } from 'react'
import { getAdminDashboard, type AdminDashboardSummary } from '../api/adminDashboardApi'
import { useAuth } from '../auth/useAuth'
import { DailyActivityChart } from '../dashboard/admin/DailyActivityChart'
import { NeedsAttentionPanel } from '../dashboard/admin/NeedsAttentionPanel'
import { TopServicesPanel } from '../dashboard/admin/TopServicesPanel'
import { formatMonth, toMonthKey } from '../dashboard/dashboardDates'
import { DashboardError, DashboardLoading, DashboardPanel } from '../dashboard/DashboardPanel'
import { StatCard, StatCardGrid } from '../dashboard/StatCard'
import { formatRupees } from '../shared/formatInr'
import { useAsyncData } from '../shared/useAsyncData'

export function AdminDashboard() {
  const { user, token } = useAuth()
  const [month, setMonth] = useState(() => toMonthKey(new Date()))

  if (!user || !token) {
    return null
  }

  return (
    <div className="workspace-page">
      <section className="workspace-hero">
        <div>
          <h1>Welcome, {user.fullName}</h1>
          <p>Track bookings, providers, and the work that needs your review.</p>
        </div>
        <label className="month-picker">
          Month
          <input
            type="month"
            value={month}
            min="2000-01"
            max="2100-12"
            onChange={(event) => {
              if (event.target.value && event.target.validity.valid) {
                setMonth(event.target.value)
              }
            }}
          />
        </label>
      </section>

      <AdminDashboardLoader key={month} token={token} month={month} />
    </div>
  )
}

function AdminDashboardLoader({ token, month }: { token: string; month: string }) {
  const loadDashboard = useCallback(() => getAdminDashboard(token, month), [token, month])
  const { data: dashboard, error, isLoading } = useAsyncData(loadDashboard, 'Unable to load the dashboard.')

  return (
    <>
      {isLoading ? <DashboardLoading message="Loading admin dashboard..." /> : null}
      <DashboardError message={error} />
      {dashboard ? <AdminDashboardContent dashboard={dashboard} /> : null}
    </>
  )
}

function AdminDashboardContent({ dashboard }: { dashboard: AdminDashboardSummary }) {
  const monthLabel = formatMonth(dashboard.month)
  const monthlyBookings = dashboard.dailyActivity.reduce((total, day) => total + day.bookingCount, 0)

  return (
    <>
      <StatCardGrid>
        <StatCard
          icon={Users}
          tone="accent"
          label="Total Customers"
          value={dashboard.totalCustomers}
          detail={`+${dashboard.newCustomersInMonth} in ${monthLabel}`}
          to="/customers"
        />
        <StatCard
          icon={Briefcase}
          tone="green"
          label="Total Providers"
          value={dashboard.totalProviders}
          detail={`${dashboard.verifiedProviders} verified`}
          to="/providers"
        />
        <StatCard
          icon={CalendarCheck}
          tone="amber"
          label="Total Bookings"
          value={dashboard.totalBookings}
          to="/admin/bookings"
        />
        <StatCard
          icon={FileClock}
          tone="red"
          label="Pending Verifications"
          value={dashboard.pendingVerifications}
          to="/providers"
        />
      </StatCardGrid>

      <DashboardPanel title="Bookings over time" subtitle={`${monthlyBookings} bookings scheduled in ${monthLabel}`}>
        <DailyActivityChart
          activity={dashboard.dailyActivity}
          metric="bookingCount"
          metricLabel="Bookings"
          emptyMessage="No bookings were scheduled in this month."
          formatValue={String}
        />
      </DashboardPanel>

      <div className="dashboard-columns">
        <DashboardPanel
          title="Booking value"
          subtitle={`${formatRupees(dashboard.bookingValue)} from completed jobs · ${dashboard.commissionPercent}% commission ${formatRupees(dashboard.commissionAmount)}`}
        >
          <DailyActivityChart
            activity={dashboard.dailyActivity}
            metric="bookingValue"
            metricLabel="Booking value"
            emptyMessage="No jobs were completed in this month."
            formatValue={formatRupees}
          />
        </DashboardPanel>
        <TopServicesPanel services={dashboard.topServices} monthLabel={monthLabel} />
      </div>

      <NeedsAttentionPanel
        pendingProviders={dashboard.pendingProviders}
        pendingVerifications={dashboard.pendingVerifications}
        unpaidJobs={dashboard.unpaidJobs}
      />
    </>
  )
}
