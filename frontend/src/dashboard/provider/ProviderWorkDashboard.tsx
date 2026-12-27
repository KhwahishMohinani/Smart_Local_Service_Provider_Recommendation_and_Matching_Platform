import { CalendarClock, CircleCheck, Inbox, Star } from 'lucide-react'
import { useCallback, useState, type ReactNode } from 'react'
import { Link } from 'react-router-dom'
import { getOwnAvailability } from '../../api/availabilityApi'
import { getProviderBookings, type Booking } from '../../api/bookingApi'
import type { ProviderProfile } from '../../api/providerApi'
import { StatusPill } from '../../components/StatusPill'
import { getProfileSectionPath } from '../../providers/providerSetup'
import { useProviderOffers } from '../../providers/useProviderOffers'
import { formatAverageRating } from '../../shared/formatAverageRating'
import { useAsyncData } from '../../shared/useAsyncData'
import { replaceBooking } from '../bookingSummary'
import { DashboardError, DashboardLoading } from '../DashboardPanel'
import { StatCard, StatCardGrid } from '../StatCard'
import { AvailabilitySummaryPanel } from './AvailabilitySummaryPanel'
import { EarningsPanel } from './EarningsPanel'
import { IncomingRequestsPanel } from './IncomingRequestsPanel'
import { NextJobPanel } from './NextJobPanel'
import { summariseAvailability, summariseProviderJobs } from './providerDashboardSummary'
import { RecentReviewsPanel } from './RecentReviewsPanel'
import { UpcomingSchedulePanel } from './UpcomingSchedulePanel'

const JOBS_REFRESH_MS = 15_000

interface ProviderWorkDashboardProps {
  token: string
  fullName: string
  profile: ProviderProfile
  notice?: ReactNode
}

export function ProviderWorkDashboard({ token, fullName, profile, notice }: ProviderWorkDashboardProps) {
  const [today] = useState(() => new Date())
  const loadJobs = useCallback(() => getProviderBookings(token), [token])
  const {
    data: jobs,
    setData: setJobs,
    error: jobsError,
    isLoading,
    reload: reloadJobs,
  } = useAsyncData(loadJobs, 'Unable to load your jobs.', (current) =>
    current?.some((job) => job.status === 'Accepted') ? JOBS_REFRESH_MS : undefined,
  )
  const loadAvailability = useCallback(() => getOwnAvailability(token), [token])
  const { data: availability, error: availabilityError } = useAsyncData(
    loadAvailability,
    'Unable to load your availability.',
  )
  const offers = useProviderOffers(token, () => void reloadJobs())
  const availabilitySummary = availability ? summariseAvailability(profile, availability, today) : null
  const summary = summariseProviderJobs(jobs ?? [], today)

  function handleJobStarted(job: Booking) {
    setJobs((current) => current && replaceBooking(current, job))
  }

  return (
    <div className="workspace-page">
      <section className="workspace-hero">
        <div>
          <h1>Welcome, {fullName}</h1>
          <p className="dashboard-hero-meta">
            {profile.businessName} <StatusPill status={profile.verificationStatus} />
          </p>
        </div>
        {availabilitySummary ? (
          <Link
            className={`status-pill ${availabilitySummary.blocker ? 'status-pill-pending' : 'status-pill-verified'}`}
            to={availabilitySummary.blocker === 'paused' ? getProfileSectionPath('location') : '/availability/weekly'}
          >
            {availabilitySummary.blocker ? 'Not receiving requests' : 'Receiving requests'}
          </Link>
        ) : null}
      </section>

      {notice}
      {isLoading ? <DashboardLoading message="Loading your jobs..." /> : null}
      <DashboardError message={jobsError} />
      {jobs ? (
        <>
          <StatCardGrid>
            <StatCard icon={Inbox} tone="accent" label="New Requests" value={offers.liveOffers.length} to="/offers" />
            <StatCard
              icon={CalendarClock}
              tone="amber"
              label="Upcoming Jobs"
              value={summary.upcomingJobs.length}
              to="/jobs"
            />
            <StatCard icon={CircleCheck} tone="green" label="Completed Jobs" value={summary.completedCount} to="/jobs" />
            <StatCard
              icon={Star}
              tone="accent"
              label="Average Rating"
              value={formatAverageRating(profile.averageRating)}
              to="/jobs"
            />
          </StatCardGrid>

          <div className="dashboard-columns dashboard-columns-wide-left">
            <IncomingRequestsPanel offers={offers} />
            <NextJobPanel token={token} job={summary.nextJob} onJobStarted={handleJobStarted} />
            <UpcomingSchedulePanel schedule={summary.schedule} today={today} />
            <EarningsPanel
              earnings={summary.monthlyEarnings}
              completedCount={summary.monthlyCompletedCount}
              unpaidJobs={summary.unpaidJobs}
            />
            <RecentReviewsPanel reviews={summary.recentReviews} />
            <AvailabilitySummaryPanel summary={availabilitySummary} error={availabilityError} />
          </div>
        </>
      ) : null}
    </div>
  )
}
