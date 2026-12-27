import { useState, type FormEvent } from 'react'
import type { WorkingHoursRange } from '../api/availabilityApi'
import {
  addRange,
  canAddRange,
  changeStart,
  clearDay,
  DAYS,
  getAddBlockedReason,
  getDayError,
  getEndOptions,
  hasWeekErrors,
  MIDNIGHT,
  removeRange,
  START_OPTIONS,
  toWeekForm,
  toWorkingHours,
  updateRange,
  type WeekForm,
} from '../providers/weekSchedule'

interface WeeklyAvailabilitySectionProps {
  workingHours: WorkingHoursRange[]
  isSaving: boolean
  /** Resolves to the saved hours, or null when saving failed. */
  onSave: (workingHours: WorkingHoursRange[]) => Promise<WorkingHoursRange[] | null>
}

export function WeeklyAvailabilitySection({ workingHours, isSaving, onSave }: WeeklyAvailabilitySectionProps) {
  const [week, setWeek] = useState<WeekForm>(() => toWeekForm(workingHours))
  const hasHoursErrors = hasWeekErrors(week)

  async function handleSaveHours(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (hasHoursErrors) {
      return
    }

    const saved = await onSave(toWorkingHours(week))
    if (saved) {
      setWeek(toWeekForm(saved))
    }
  }

  return (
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
                    onChange={(event) => {
                      const enabled = event.target.checked
                      setWeek((current) => (enabled ? addRange(current, day) : clearDay(current, day)))
                    }}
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
                        onChange={(event) => {
                          const start = event.target.value
                          setWeek((current) => changeStart(current, day, index, start))
                        }}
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
                        onChange={(event) => {
                          const end = event.target.value
                          setWeek((current) => updateRange(current, day, index, { end }))
                        }}
                      >
                        {getEndOptions(range).map((value) => (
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
                          onClick={() => setWeek((current) => addRange(current, day))}
                        >
                          +
                        </button>
                      ) : (
                        <button
                          type="button"
                          className="icon-button icon-button-danger"
                          aria-label={`Remove range ${index + 1} for ${day}`}
                          onClick={() => setWeek((current) => removeRange(current, day, index))}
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
          <button type="submit" disabled={isSaving || hasHoursErrors}>
            {isSaving ? 'Saving...' : 'Save working hours'}
          </button>
        </div>
      </form>
    </section>
  )
}
