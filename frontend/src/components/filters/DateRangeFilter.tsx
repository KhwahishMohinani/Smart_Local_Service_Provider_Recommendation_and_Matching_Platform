import { useState } from 'react'
import { isValidFilterDate, MAX_FILTER_DATE, MIN_FILTER_DATE, rangeKeys, type FilterValues } from './tableFilters'

interface DateRangeFilterProps {
  filterKey: string
  label: string
  values: FilterValues
  onChange: (changes: Record<string, string>) => void
}

export function DateRangeFilter({ filterKey, label, values, onChange }: DateRangeFilterProps) {
  const keys = rangeKeys(filterKey)
  const from = values[keys.from] ?? ''
  const to = values[keys.to] ?? ''

  function changeFrom(nextFrom: string) {
    onChange(nextFrom && to && nextFrom > to ? { [keys.from]: nextFrom, [keys.to]: nextFrom } : { [keys.from]: nextFrom })
  }

  function changeTo(nextTo: string) {
    onChange(nextTo && from && nextTo < from ? { [keys.from]: nextTo, [keys.to]: nextTo } : { [keys.to]: nextTo })
  }

  return (
    <div className="filter-range" role="group" aria-label={label}>
      <span className="filter-range-label">{label}</span>
      <DateInput label={`${label} from`} value={from} onChange={changeFrom} />
      <span className="filter-range-dash" aria-hidden="true">
        –
      </span>
      <DateInput label={`${label} to`} value={to} onChange={changeTo} />
    </div>
  )
}

function DateInput({ label, value, onChange }: { label: string; value: string; onChange: (value: string) => void }) {
  const [draft, setDraft] = useState(value)
  const [appliedValue, setAppliedValue] = useState(value)

  if (value !== appliedValue) {
    setAppliedValue(value)
    setDraft(value)
  }

  function handleChange(nextValue: string) {
    setDraft(nextValue)
    // Typing a year passes through partial values such as 0002-12-27.
    if (nextValue === '' || isValidFilterDate(nextValue)) {
      onChange(nextValue)
    }
  }

  return (
    <input
      className="filter-control"
      type="date"
      aria-label={label}
      min={MIN_FILTER_DATE}
      max={MAX_FILTER_DATE}
      value={draft}
      onChange={(event) => handleChange(event.target.value)}
      onBlur={() => setDraft(value)}
    />
  )
}
