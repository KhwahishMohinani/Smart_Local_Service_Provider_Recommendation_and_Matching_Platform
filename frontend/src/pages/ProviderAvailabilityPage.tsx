import { useEffect, useState, type FormEvent } from 'react'
import {
  addOwnTimeOff,
  getOwnAvailability,
  removeOwnTimeOff,
  saveOwnWorkingHours,
  type ProviderAvailability,
  type TimeOff,
  type WorkingHoursRange,
} from '../api/availabilityApi'
import { useAuth } from '../auth/useAuth'
import { DataTable } from '../components/DataTable'
import { TimeOffDialog } from '../components/TimeOffDialog'
import { formatLocalDateTime } from '../customers/formatServiceRequest'

const DAYS = ['Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday', 'Sunday'] as const
const MIDNIGHT = '00:00'
const MAX_RANGES_PER_DAY = 4
const START_OPTIONS = Array.from({ length: 24 }, (_, hour) => toHourValue(hour))
const END_OPTIONS = [...START_OPTIONS.slice(1), MIDNIGHT]

interface DayRange {
  start: string
  end: string
}

type WeekForm = Record<string, DayRange[]>

const emptyTimeOffForm = { startsAt: '', endsAt: '', reason: '' }

export type AvailabilitySection = 'weekly' | 'time-off'

export function ProviderAvailabilityPage({ section }: { section: AvailabilitySection }) {
  const { token } = useAuth()
  const [week, setWeek] = useState<WeekForm>(() => toWeekForm([]))
  const [timeOff, setTimeOff] = useState<TimeOff[]>([])
  const [timeOffForm, setTimeOffForm] = useState(emptyTimeOffForm)
  const [isTimeOffDialogOpen, setIsTimeOffDialogOpen] = useState(false)
  const [error, setError] = useState('')
  const [statusMessage, setStatusMessage] = useState('')
  const [isLoading, setIsLoading] = useState(true)
  const [savingSection, setSavingSection] = useState<'hours' | 'timeOff' | null>(null)

  useEffect(() => {
    if (!token) {
      return
    }

    let isMounted = true

    async function loadAvailability() {
      if (!token) {
        return
      }

      try {
        const availability = await getOwnAvailability(token)
        if (isMounted) {
          applyAvailability(availability)
        }
      } catch (loadError) {
        if (isMounted) {
          setError(loadError instanceof Error ? loadError.message : 'Unable to load your availability.')
        }
      } finally {
        if (isMounted) {
          setIsLoading(false)
        }
      }
    }

    void loadAvailability()
    return () => {
      isMounted = false
    }
  }, [token])

  if (!token) {
    return null
  }

  function applyAvailability(availability: ProviderAvailability) {
    setWeek(toWeekForm(availability.workingHours))
    setTimeOff(availability.timeOff)
  }

  async function run(
    section: 'hours' | 'timeOff',
    action: () => Promise<ProviderAvailability>,
    successMessage: string,
  ) {
    setError('')
    setStatusMessage('')
    setSavingSection(section)

    try {
      applyAvailability(await action())
      setStatusMessage(successMessage)
      return true
    } catch (saveError) {
      setError(saveError instanceof Error ? saveError.message : 'Your availability could not be saved.')
      return false
    } finally {
      setSavingSection(null)
    }
  }

  function updateRange(day: string, index: number, change: Partial<DayRange>) {
    setWeek((current) => ({
      ...current,
      [day]: current[day].map((range, rangeIndex) => (rangeIndex === index ? { ...range, ...change } : range)),
    }))
  }

  function changeStart(day: string, index: number, start: string) {
    const range = week[day][index]
    const end = toMinutes(range.end, true) > toMinutes(start) ? range.end : nextHour(start)
    updateRange(day, index, { start, end })
  }

  function addRange(day: string) {
    setWeek((current) => {
      if (!canAddRange(current[day])) {
        return current
      }

      const latestEnd = getLatestEnd(current[day])
      const next = latestEnd ? { start: latestEnd, end: MIDNIGHT } : { start: '09:00', end: '19:00' }
      return { ...current, [day]: [...current[day], next] }
    })
  }

  function setDayEnabled(day: string, enabled: boolean) {
    if (enabled) {
      addRange(day)
    } else {
      setWeek((current) => ({ ...current, [day]: [] }))
    }
  }

  function removeRange(day: string, index: number) {
    setWeek((current) => ({ ...current, [day]: current[day].filter((_, rangeIndex) => rangeIndex !== index) }))
  }

  async function handleSaveHours(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (!token) {
      return
    }

    if (DAYS.some((day) => getDayError(week[day]))) {
      return
    }

    await run('hours', () => saveOwnWorkingHours(token, toWorkingHours(week)), 'Working hours saved.')
  }

  async function handleAddTimeOff(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (!token) {
      return
    }

    const saved = await run(
      'timeOff',
      () =>
        addOwnTimeOff(token, {
          startsAt: `${timeOffForm.startsAt}:00`,
          endsAt: `${timeOffForm.endsAt}:00`,
          reason: timeOffForm.reason,
        }),
      'Time off added.',
    )
    if (saved) {
      setTimeOffForm(emptyTimeOffForm)
      setIsTimeOffDialogOpen(false)
    }
  }

  function openTimeOffDialog() {
    setError('')
    setStatusMessage('')
    setTimeOffForm(emptyTimeOffForm)
    setIsTimeOffDialogOpen(true)
  }

  function closeTimeOffDialog() {
    setIsTimeOffDialogOpen(false)
    setTimeOffForm(emptyTimeOffForm)
    setError('')
  }

  const hasHoursErrors = DAYS.some((day) => getDayError(week[day]))

  if (isLoading) {
    return (
      <section className="workspace-card">
        <p>Loading availability...</p>
      </section>
    )
  }

  return (
    <div className="workspace-page">
      <section className="workspace-hero">
        <div>
          <p className="eyebrow">Provider</p>
          <h1>{section === 'weekly' ? 'Weekly availability' : 'Time off'}</h1>
          <p>
            Customers book one-hour slots that start on the hour. You only receive requests for slots that fit
            inside your working hours and do not clash with time off or another job.
          </p>
        </div>
      </section>

      {section === 'weekly' ? (
        <section className="workspace-card">
          <h2>Weekly availability</h2>
          <p className="field-hint">Set the days you work and your hours for each day.</p>
          <form className="stack-form" onSubmit={handleSaveHours}>
            <div className="week-schedule">
              {DAYS.map((day) => {
                const ranges = week[day]
                const isWorking = ranges.length > 0
                const dayError = getDayError(ranges)
                const canAdd = canAddRange(ranges)
                return (
                  <div key={day} className="day-row">
                    <label className="day-toggle">
                      <input
                        type="checkbox"
                        role="switch"
                        checked={isWorking}
                        onChange={(event) => setDayEnabled(day, event.target.checked)}
                      />
                      <span className="day-toggle-track" aria-hidden="true" />
                      <span className="day-name">{day}</span>
                    </label>

                    <div className="day-ranges">
                      {!isWorking ? <p className="field-hint">Unavailable</p> : null}
                      {ranges.map((range, index) => (
                        <div key={index} className={dayError ? 'time-range has-error' : 'time-range'}>
                          <span className="time-range-label">From</span>
                          <select
                            aria-label={`${day} start time ${index + 1}`}
                            aria-invalid={dayError ? true : undefined}
                            value={range.start}
                            onChange={(event) => changeStart(day, index, event.target.value)}
                          >
                            {START_OPTIONS.map((value) => (
                              <option key={value} value={value}>
                                {value}
                              </option>
                            ))}
                          </select>
                          <span className="time-range-dash">–</span>
                          <span className="time-range-label">To</span>
                          <select
                            aria-label={`${day} end time ${index + 1}`}
                            aria-invalid={dayError ? true : undefined}
                            value={range.end}
                            onChange={(event) => updateRange(day, index, { end: event.target.value })}
                          >
                            {END_OPTIONS.filter(
                              (value) => value === range.end || toMinutes(value, true) > toMinutes(range.start),
                            ).map((value) => (
                              <option key={value} value={value}>
                                {value === MIDNIGHT ? 'Midnight' : value}
                              </option>
                            ))}
                          </select>
                          {index === 0 ? (
                            <button
                              type="button"
                              className="icon-button"
                              aria-label={`Add another range for ${day}`}
                              title={canAdd ? undefined : getAddBlockedReason(ranges)}
                              disabled={!canAdd}
                              onClick={() => addRange(day)}
                            >
                              +
                            </button>
                          ) : (
                            <button
                              type="button"
                              className="icon-button icon-button-danger"
                              aria-label={`Remove range ${index + 1} for ${day}`}
                              onClick={() => removeRange(day, index)}
                            >
                              ×
                            </button>
                          )}
                        </div>
                      ))}
                      {dayError ? (
                        <p className="form-error" role="alert">
                          {dayError}
                        </p>
                      ) : null}
                    </div>
                  </div>
                )
              })}
            </div>
            {hasHoursErrors ? <p className="field-hint">Fix the highlighted days to save.</p> : null}
            <div className="action-row">
              <button type="submit" disabled={savingSection === 'hours' || hasHoursErrors}>
                {savingSection === 'hours' ? 'Saving...' : 'Save working hours'}
              </button>
            </div>
          </form>
        </section>
      ) : (
        <section className="workspace-card">
          <div className="section-heading">
            <h2>Time off</h2>
            <button type="button" onClick={openTimeOffDialog}>
              Add time off
            </button>
          </div>

          <DataTable
            columns={[
              { key: 'from', header: 'From', render: (block) => formatLocalDateTime(block.startsAt) },
              { key: 'until', header: 'Until', render: (block) => formatLocalDateTime(block.endsAt) },
              { key: 'reason', header: 'Reason', render: (block) => block.reason || '—' },
            ]}
            rows={timeOff}
            getRowId={(block) => block.id}
            emptyMessage="No upcoming time off."
            actionsLabel={() => 'Time off actions'}
            getRowActions={(block) => [
              {
                id: 'remove',
                label: 'Remove',
                tone: 'danger',
                onSelect: () => void run('timeOff', () => removeOwnTimeOff(token, block.id), 'Time off removed.'),
              },
            ]}
          />

          {isTimeOffDialogOpen ? (
            <TimeOffDialog
              form={timeOffForm}
              onChange={setTimeOffForm}
              isSaving={savingSection === 'timeOff'}
              error={error}
              onSubmit={handleAddTimeOff}
              onCancel={closeTimeOffDialog}
            />
          ) : null}
        </section>
      )}

      {error && !isTimeOffDialogOpen ? <p className="form-error" role="alert">{error}</p> : null}
      {statusMessage ? <p className="status-message">{statusMessage}</p> : null}
    </div>
  )
}

function toHourValue(hour: number): string {
  return `${String(hour).padStart(2, '0')}:00`
}

function toMinutes(value: string, isEnd = false): number {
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

function getAddBlockedReason(ranges: DayRange[]): string {
  if (ranges.length >= MAX_RANGES_PER_DAY) {
    return `You can add up to ${MAX_RANGES_PER_DAY} ranges per day.`
  }

  return 'Your hours already run until midnight.'
}

function canAddRange(ranges: DayRange[]): boolean {
  return ranges.length < MAX_RANGES_PER_DAY && getLatestEnd(ranges) !== MIDNIGHT
}

function getDayError(ranges: DayRange[]): string {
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

function toWeekForm(workingHours: WorkingHoursRange[]): WeekForm {
  const week: WeekForm = Object.fromEntries(DAYS.map((day) => [day, [] as DayRange[]]))
  for (const range of workingHours) {
    week[range.dayOfWeek]?.push({ start: range.startTime.slice(0, 5), end: range.endTime.slice(0, 5) })
  }

  return week
}

function toWorkingHours(week: WeekForm): WorkingHoursRange[] {
  return DAYS.flatMap((day) =>
    week[day].map((range) => ({ dayOfWeek: day, startTime: `${range.start}:00`, endTime: `${range.end}:00` })),
  )
}
