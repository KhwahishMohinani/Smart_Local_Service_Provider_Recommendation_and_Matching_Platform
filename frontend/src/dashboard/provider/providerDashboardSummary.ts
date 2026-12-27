import type { ProviderAvailability, TimeOff } from '../../api/availabilityApi'
import { isUnpaidCompleted, type Booking } from '../../api/bookingApi'
import type { ProviderProfile } from '../../api/providerApi'
import { DAYS, toWeekForm, type DayRange } from '../../providers/weekSchedule'
import { calculatePartnerTakeHome } from '../../shared/rateCard'
import { byLatestSlot, bySoonestSlot, findNextBooking, isCompleted } from '../bookingSummary'
import { getDateKey, toMonthKey } from '../dashboardDates'

const RECENT_REVIEW_LIMIT = 3

export interface ScheduleDay {
  dateKey: string
  jobs: Booking[]
}

export interface AvailabilitySummary {
  todayHours: DayRange[]
  nextTimeOff: TimeOff | null
  blocker: 'paused' | 'no-hours' | null
}

export function summariseProviderJobs(jobs: Booking[], today: Date) {
  const upcomingJobs = jobs.filter((job) => job.status === 'Accepted').sort(bySoonestSlot)
  const completedJobs = jobs.filter(isCompleted).sort(byLatestSlot)
  const currentMonth = toMonthKey(today)
  const completedThisMonth = completedJobs.filter((job) => job.slotStart.startsWith(currentMonth))

  return {
    nextJob: findNextBooking(jobs),
    upcomingJobs,
    schedule: groupByDay(upcomingJobs),
    completedCount: completedJobs.length,
    monthlyEarnings: completedThisMonth.reduce((total, job) => total + calculatePartnerTakeHome(job.price), 0),
    monthlyCompletedCount: completedThisMonth.length,
    unpaidJobs: completedJobs.filter((job) => isUnpaidCompleted(job.status, job.paymentStatus)),
    recentReviews: completedJobs.filter((job) => job.customerRatingStars !== null).slice(0, RECENT_REVIEW_LIMIT),
  }
}

export function summariseAvailability(
  profile: ProviderProfile,
  availability: ProviderAvailability,
  now: Date,
): AvailabilitySummary {
  const today = DAYS[(now.getDay() + 6) % 7]
  const upcomingTimeOff = availability.timeOff
    .filter((block) => new Date(block.endsAt) > now)
    .sort((first, second) => first.startsAt.localeCompare(second.startsAt))

  return {
    todayHours: toWeekForm(availability.workingHours)[today],
    nextTimeOff: upcomingTimeOff[0] ?? null,
    blocker: findAvailabilityBlocker(profile, availability),
  }
}

function findAvailabilityBlocker(
  profile: ProviderProfile,
  availability: ProviderAvailability,
): AvailabilitySummary['blocker'] {
  if (!profile.isAvailable) {
    return 'paused'
  }

  return availability.workingHours.length === 0 ? 'no-hours' : null
}

function groupByDay(jobs: Booking[]): ScheduleDay[] {
  const days = new Map<string, Booking[]>()
  for (const job of jobs) {
    const dateKey = getDateKey(job.slotStart)
    days.set(dateKey, [...(days.get(dateKey) ?? []), job])
  }

  return Array.from(days, ([dateKey, dayJobs]) => ({ dateKey, jobs: dayJobs }))
}
