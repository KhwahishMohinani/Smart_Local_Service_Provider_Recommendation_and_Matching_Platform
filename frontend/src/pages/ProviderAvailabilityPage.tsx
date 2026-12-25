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
import { RequiredLabel } from '../components/RequiredLabel'
import { formatLocalDateTime } from '../customers/formatServiceRequest'

const DAYS = ['Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday', 'Sunday'] as const
const MIDNIGHT = '00:00'
const START_OPTIONS = Array.from({ length: 24 }, (_, hour) => toHourValue(hour))
const END_OPTIONS = [...START_OPTIONS.slice(1), MIDNIGHT]

interface DayRange {
  start: string
  end: string
}

type WeekForm = Record<string, DayRange[]>

const emptyTimeOffForm = { startsAt: '', endsAt: '', reason: '' }

export function ProviderAvailabilityPage() {
  const { token } = useAuth()
  const [week, setWeek] = useState<WeekForm>(() => toWeekForm([]))
  const [timeOff, setTimeOff] = useState<TimeOff[]>([])
  const [timeOffForm, setTimeOffForm] = useState(emptyTimeOffForm)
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

  function addRange(day: string) {
    setWeek((current) => {
      const last = current[day].at(-1)
      const next = last ? { start: last.end === MIDNIGHT ? '18:00' : last.end, end: MIDNIGHT } : { start: '09:00', end: '19:00' }
      return { ...current, [day]: [...current[day], next] }
    })
  }

  function removeRange(day: string, index: number) {
    setWeek((current) => ({ ...current, [day]: current[day].filter((_, rangeIndex) => rangeIndex !== index) }))
  }

  async function handleSaveHours(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (!token) {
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
    }
  }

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
          <h1>Availability</h1>
          <p>
            Customers book one-hour slots that start on the hour. You only receive requests for slots that fit
            inside your working hours and do not clash with time off or another job.
          </p>
        </div>
      </section>

      <section className="workspace-card">
        <h2>Weekly working hours</h2>
        <form className="stack-form" onSubmit={handleSaveHours}>
          {DAYS.map((day) => (
            <fieldset key={day} className="subcategory-fieldset">
              <legend>{day}</legend>
              {week[day].length === 0 ? <p className="field-hint">Not working</p> : null}
              {week[day].map((range, index) => (
                <div key={index} className="form-grid">
                  <label>
                    From
                    <select
                      value={range.start}
                      onChange={(event) => updateRange(day, index, { start: event.target.value })}
                    >
                      {START_OPTIONS.map((value) => (
                        <option key={value} value={value}>
                          {value}
                        </option>
                      ))}
                    </select>
                  </label>
                  <label>
                    Until
                    <select value={range.end} onChange={(event) => updateRange(day, index, { end: event.target.value })}>
                      {END_OPTIONS.map((value) => (
                        <option key={value} value={value}>
                          {value === MIDNIGHT ? 'Midnight' : value}
                        </option>
                      ))}
                    </select>
                  </label>
                  <button type="button" className="secondary-button" onClick={() => removeRange(day, index)}>
                    Remove
                  </button>
                </div>
              ))}
              <button type="button" className="secondary-button" onClick={() => addRange(day)}>
                {week[day].length === 0 ? 'Add working hours' : 'Add another range'}
              </button>
            </fieldset>
          ))}
          <div className="action-row">
            <button type="submit" disabled={savingSection === 'hours'}>
              {savingSection === 'hours' ? 'Saving...' : 'Save working hours'}
            </button>
          </div>
        </form>
      </section>

      <section className="workspace-card">
        <h2>Time off</h2>
        {timeOff.length === 0 ? <p className="field-hint">No upcoming time off.</p> : null}
        <ul className="item-list">
          {timeOff.map((block) => (
            <li key={block.id}>
              <div className="section-heading">
                <div>
                  <strong>
                    {formatLocalDateTime(block.startsAt)} – {formatLocalDateTime(block.endsAt)}
                  </strong>
                  {block.reason ? <p>{block.reason}</p> : null}
                </div>
                <button
                  type="button"
                  className="secondary-button"
                  disabled={savingSection === 'timeOff'}
                  onClick={() => void run('timeOff', () => removeOwnTimeOff(token, block.id), 'Time off removed.')}
                >
                  Remove
                </button>
              </div>
            </li>
          ))}
        </ul>

        <form className="stack-form" onSubmit={handleAddTimeOff}>
          <div className="form-grid">
            <label>
              <RequiredLabel>From</RequiredLabel>
              <input
                type="datetime-local"
                step={3600}
                value={timeOffForm.startsAt}
                onChange={(event) => setTimeOffForm((current) => ({ ...current, startsAt: event.target.value }))}
                required
              />
            </label>
            <label>
              <RequiredLabel>Until</RequiredLabel>
              <input
                type="datetime-local"
                step={3600}
                value={timeOffForm.endsAt}
                onChange={(event) => setTimeOffForm((current) => ({ ...current, endsAt: event.target.value }))}
                required
              />
            </label>
          </div>
          <label>
            Reason (optional)
            <input
              value={timeOffForm.reason}
              maxLength={200}
              onChange={(event) => setTimeOffForm((current) => ({ ...current, reason: event.target.value }))}
              placeholder="e.g. Family function"
            />
          </label>
          <div className="action-row">
            <button type="submit" disabled={savingSection === 'timeOff'}>
              Add time off
            </button>
          </div>
        </form>
      </section>

      {error ? <p className="form-error" role="alert">{error}</p> : null}
      {statusMessage ? <p className="status-message">{statusMessage}</p> : null}
    </div>
  )
}

function toHourValue(hour: number): string {
  return `${String(hour).padStart(2, '0')}:00`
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
