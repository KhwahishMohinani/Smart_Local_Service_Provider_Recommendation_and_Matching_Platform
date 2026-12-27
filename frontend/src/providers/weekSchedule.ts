import type { WorkingHoursRange } from '../api/availabilityApi'

export const DAYS = ['Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday', 'Sunday'] as const
export const MIDNIGHT = '00:00'
const MAX_RANGES_PER_DAY = 4
export const START_OPTIONS = Array.from({ length: 24 }, (_, hour) => toHourValue(hour))
const END_OPTIONS = [...START_OPTIONS.slice(1), MIDNIGHT]

export interface DayRange {
  start: string
  end: string
}

export type WeekForm = Record<string, DayRange[]>

function toHourValue(hour: number): string {
  return `${String(hour).padStart(2, '0')}:00`
}

export function toMinutes(value: string, isEnd = false): number {
  if (isEnd && value === MIDNIGHT) {
    return 24 * 60
  }

  const [hours, minutes] = value.split(':').map(Number)
  return hours * 60 + minutes
}

function nextHour(value: string): string {
  const hour = Number(value.slice(0, 2)) + 1
  return hour === 24 ? MIDNIGHT : toHourValue(hour)
}

function getLatestEnd(ranges: DayRange[]): string | null {
  return ranges.reduce<string | null>(
    (latest, range) => (latest === null || toMinutes(range.end, true) > toMinutes(latest, true) ? range.end : latest),
    null,
  )
}

export function getEndOptions(range: DayRange): string[] {
  return END_OPTIONS.filter((value) => value === range.end || toMinutes(value, true) > toMinutes(range.start))
}

export function getAddBlockedReason(ranges: DayRange[]): string {
  if (ranges.length >= MAX_RANGES_PER_DAY) {
    return `You can add up to ${MAX_RANGES_PER_DAY} ranges per day.`
  }

  return 'Your hours already run until midnight.'
}

export function canAddRange(ranges: DayRange[]): boolean {
  return ranges.length < MAX_RANGES_PER_DAY && getLatestEnd(ranges) !== MIDNIGHT
}

export function getDayError(ranges: DayRange[]): string {
  if (ranges.some((range) => toMinutes(range.end, true) <= toMinutes(range.start))) {
    return 'Each range must end after it starts.'
  }

  const sorted = [...ranges].sort((a, b) => toMinutes(a.start) - toMinutes(b.start))
  for (let index = 1; index < sorted.length; index++) {
    if (toMinutes(sorted[index].start) < toMinutes(sorted[index - 1].end, true)) {
      return 'These time ranges overlap.'
    }
  }

  return ''
}

export function hasWeekErrors(week: WeekForm): boolean {
  return DAYS.some((day) => getDayError(week[day]))
}

export function updateRange(week: WeekForm, day: string, index: number, change: Partial<DayRange>): WeekForm {
  return {
    ...week,
    [day]: week[day].map((range, rangeIndex) => (rangeIndex === index ? { ...range, ...change } : range)),
  }
}

/** Moves the start and keeps the end after it. */
export function changeStart(week: WeekForm, day: string, index: number, start: string): WeekForm {
  const range = week[day][index]
  const end = toMinutes(range.end, true) > toMinutes(start) ? range.end : nextHour(start)
  return updateRange(week, day, index, { start, end })
}

export function addRange(week: WeekForm, day: string): WeekForm {
  if (!canAddRange(week[day])) {
    return week
  }

  const latestEnd = getLatestEnd(week[day])
  const next = latestEnd ? { start: latestEnd, end: MIDNIGHT } : { start: '09:00', end: '19:00' }
  return { ...week, [day]: [...week[day], next] }
}

export function clearDay(week: WeekForm, day: string): WeekForm {
  return { ...week, [day]: [] }
}

export function removeRange(week: WeekForm, day: string, index: number): WeekForm {
  return { ...week, [day]: week[day].filter((_, rangeIndex) => rangeIndex !== index) }
}

export function toWeekForm(workingHours: WorkingHoursRange[]): WeekForm {
  const week: WeekForm = Object.fromEntries(DAYS.map((day) => [day, [] as DayRange[]]))
  for (const range of workingHours) {
    week[range.dayOfWeek]?.push({ start: range.startTime.slice(0, 5), end: range.endTime.slice(0, 5) })
  }

  return week
}

export function toWorkingHours(week: WeekForm): WorkingHoursRange[] {
  return DAYS.flatMap((day) =>
    week[day].map((range) => ({ dayOfWeek: day, startTime: `${range.start}:00`, endTime: `${range.end}:00` })),
  )
}
