import { CalendarClock, CircleCheck, Search, Wallet } from 'lucide-react'
import { Link } from 'react-router-dom'
import { useAuth } from '../auth/useAuth'
import { DASHBOARD_ORIGIN } from '../customers/requestFormOrigin'
import { ActiveRequestsPanel } from '../dashboard/customer/ActiveRequestsPanel'
import { BrowseServicesPanel } from '../dashboard/customer/BrowseServicesPanel'
import { CustomerAlert } from '../dashboard/customer/CustomerAlert'
import { summariseCustomerActivity } from '../dashboard/customer/customerDashboardSummary'
import { HowItWorksPanel } from '../dashboard/customer/HowItWorksPanel'
import { NextBookingPanel } from '../dashboard/customer/NextBookingPanel'
import { RecentServicesPanel } from '../dashboard/customer/RecentServicesPanel'
import { useCustomerActivity } from '../dashboard/customer/useCustomerActivity'
import { DashboardError, DashboardLoading } from '../dashboard/DashboardPanel'
import { StatCard, StatCardGrid } from '../dashboard/StatCard'
import { formatRupees } from '../shared/formatInr'
import { RequestServiceLink } from './RequestServiceLink'

export function CustomerDashboard() {
  const { user, token } = useAuth()

  if (!user || !token) {
    return null
  }

  return <CustomerDashboardContent token={token} fullName={user.fullName} />
}

function CustomerDashboardContent({ token, fullName }: { token: string; fullName: string }) {
  const { activity, hasUnpaidJob, error, isLoading, updateBooking } = useCustomerActivity(token)
  const summary = activity ? summariseCustomerActivity(activity.requests, activity.bookings) : null
  const canRequest = !hasUnpaidJob

  return (
    <div className="workspace-page">
      <section className="workspace-hero">
        <div>
          <h1>Welcome, {fullName}</h1>
          <p>Request a service and we will match you with a verified provider nearby.</p>
        </div>
        {hasUnpaidJob ? (
          <Link className="secondary-link" to="/bookings">
            View unpaid job
          </Link>
        ) : (
          <RequestServiceLink origin={DASHBOARD_ORIGIN} />
        )}
      </section>

      <CustomerAlert
        token={token}
        hasUnpaidJob={hasUnpaidJob}
        bookingToRate={summary?.bookingToRate ?? null}
        onRated={updateBooking}
      />

      {isLoading ? <DashboardLoading message="Loading your dashboard..." /> : null}
      <DashboardError message={error} />

      {summary && !summary.hasHistory ? (
        <>
          <BrowseServicesPanel token={token} canRequest={canRequest} />
          <HowItWorksPanel />
        </>
      ) : null}

      {summary?.hasHistory ? (
        <>
          <StatCardGrid>
            <StatCard
              icon={Search}
              tone="amber"
              label="Active Requests"
              value={summary.activeRequests.length}
              to="/requests"
            />
            <StatCard
              icon={CalendarClock}
              tone="accent"
              label="Upcoming Bookings"
              value={summary.upcomingCount}
              to="/bookings"
            />
            <StatCard
              icon={CircleCheck}
              tone="green"
              label="Completed Services"
              value={summary.completedCount}
              to="/bookings"
            />
            <StatCard icon={Wallet} tone="accent" label="Total Spent" value={formatRupees(summary.totalSpent)} />
          </StatCardGrid>

          <div className="dashboard-columns dashboard-columns-wide-left">
            <NextBookingPanel booking={summary.nextBooking} />
            <ActiveRequestsPanel requests={summary.activeRequests} />
          </div>

          <BrowseServicesPanel token={token} canRequest={canRequest} />
          <RecentServicesPanel bookings={summary.recentServices} canRequest={canRequest} />
        </>
      ) : null}
    </div>
  )
}
