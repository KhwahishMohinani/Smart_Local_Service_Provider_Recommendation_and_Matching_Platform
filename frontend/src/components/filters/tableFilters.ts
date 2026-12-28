import { formatStatus } from '../../providers/formatStatus'

export const MAX_FILTER_TEXT_LENGTH = 100
export const MIN_FILTER_DATE = '2000-01-01'
export const MAX_FILTER_DATE = '2100-12-31'

export interface FilterOption {
  value: string
  label: string
}

interface FilterBase {
  key: string
  label: string
}

export type FilterDefinition =
  | (FilterBase & { type: 'text' })
  | (FilterBase & { type: 'select'; options: readonly FilterOption[] })
  | (FilterBase & { type: 'dateRange' })

/** Flat filter values. A date range stores its ends under `${key}From` and `${key}To`. */
export type FilterValues = Readonly<Record<string, string>>

export type RowFilter<T> =
  | (FilterBase & { type: 'text'; getValue: (row: T) => string | null | undefined })
  | (FilterBase & {
      type: 'select'
      options: readonly FilterOption[]
      getValue: (row: T) => string | null | undefined
    })
  | (FilterBase & { type: 'dateRange'; getValue: (row: T) => string })

export function rangeKeys(key: string) {
  return { from: `${key}From`, to: `${key}To` }
}

export function valueKeys(filter: FilterDefinition): string[] {
  if (filter.type === 'dateRange') {
    const { from, to } = rangeKeys(filter.key)
    return [from, to]
  }
  return [filter.key]
}

export function hasFilterValue(filter: FilterDefinition, values: FilterValues): boolean {
  return valueKeys(filter).some((key) => Boolean(values[key]))
}

export function statusOptions(statuses: readonly string[]): FilterOption[] {
  return statuses.map((status) => ({ value: status, label: formatStatus(status) }))
}

export function isValidFilterDate(value: string): boolean {
  if (!/^\d{4}-\d{2}-\d{2}$/.test(value) || value < MIN_FILTER_DATE || value > MAX_FILTER_DATE) {
    return false
  }
  const date = new Date(`${value}T00:00:00Z`)
  return !Number.isNaN(date.getTime()) && date.toISOString().slice(0, 10) === value
}

export function filterRows<T>(rows: T[], filters: readonly RowFilter<T>[], values: FilterValues): T[] {
  const activeFilters = filters.filter((filter) => hasFilterValue(filter, values))
  if (activeFilters.length === 0) {
    return rows
  }
  return rows.filter((row) => activeFilters.every((filter) => matchesFilter(row, filter, values)))
}

function matchesFilter<T>(row: T, filter: RowFilter<T>, values: FilterValues): boolean {
  if (filter.type === 'dateRange') {
    const { from, to } = rangeKeys(filter.key)
    const day = filter.getValue(row).slice(0, 10)
    return (!values[from] || day >= values[from]) && (!values[to] || day <= values[to])
  }

  const rowValue = filter.getValue(row) ?? ''
  const wanted = values[filter.key]
  if (filter.type === 'select') {
    return rowValue === wanted
  }
  return rowValue.toLocaleLowerCase().includes(wanted.toLocaleLowerCase())
}
