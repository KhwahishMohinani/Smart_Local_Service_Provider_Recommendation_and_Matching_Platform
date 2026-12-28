import { ChevronDown, ListFilter } from 'lucide-react'
import { useId, useState } from 'react'
import { DateRangeFilter } from './DateRangeFilter'
import { SelectFilter } from './SelectFilter'
import { hasFilterValue, valueKeys, type FilterDefinition, type FilterValues } from './tableFilters'
import { TextFilter } from './TextFilter'
import { usePopover } from './usePopover'

interface TableFilterBarProps {
  filters: readonly FilterDefinition[]
  values: FilterValues
  onChange: (changes: Record<string, string>) => void
  onClear: () => void
  searchDelayMs?: number
}

export function TableFilterBar({ filters, values, onChange, onClear, searchDelayMs = 0 }: TableFilterBarProps) {
  const [openKeys, setOpenKeys] = useState<string[]>(() => initialOpenKeys(filters, values))
  const openFilters = filters.filter((filter) => openKeys.includes(filter.key) || hasFilterValue(filter, values))
  const isOpen = (key: string) => openFilters.some((filter) => filter.key === key)

  function toggleFilter(filter: FilterDefinition) {
    const currentKeys = openFilters.map((open) => open.key)
    if (!isOpen(filter.key)) {
      setOpenKeys([...currentKeys, filter.key])
      return
    }

    setOpenKeys(currentKeys.filter((key) => key !== filter.key))
    if (hasFilterValue(filter, values)) {
      onChange(Object.fromEntries(valueKeys(filter).map((key) => [key, ''])))
    }
  }

  function clearAll() {
    setOpenKeys([])
    onClear()
  }

  return (
    <div className="table-filters" role="search" aria-label="Table filters">
      <AddFilterMenu filters={filters} isSelected={isOpen} onToggle={toggleFilter} />
      {openFilters.map((filter) => {
        const value = values[filter.key] ?? ''
        const applyChanges = (changes: Record<string, string>) => {
          setOpenKeys((current) => (current.includes(filter.key) ? current : [...current, filter.key]))
          onChange(changes)
        }
        const change = (nextValue: string) => applyChanges({ [filter.key]: nextValue })

        if (filter.type === 'select') {
          return (
            <SelectFilter
              key={filter.key}
              label={filter.label}
              options={filter.options}
              value={value}
              onChange={change}
            />
          )
        }
        if (filter.type === 'dateRange') {
          return (
            <DateRangeFilter
              key={filter.key}
              filterKey={filter.key}
              label={filter.label}
              values={values}
              onChange={applyChanges}
            />
          )
        }
        return (
          <TextFilter key={filter.key} label={filter.label} value={value} delayMs={searchDelayMs} onChange={change} />
        )
      })}
      {openFilters.length > 0 ? (
        <button type="button" className="filter-control filter-button" onClick={clearAll}>
          Clear All
        </button>
      ) : null}
    </div>
  )
}

function AddFilterMenu({
  filters,
  isSelected,
  onToggle,
}: {
  filters: readonly FilterDefinition[]
  isSelected: (key: string) => boolean
  onToggle: (filter: FilterDefinition) => void
}) {
  const popover = usePopover()
  const menuId = useId()

  return (
    <div className="filter-popover" ref={popover.containerRef} onBlur={popover.handleBlur}>
      <button
        ref={popover.triggerRef}
        type="button"
        className="filter-control filter-button"
        aria-expanded={popover.isOpen}
        aria-controls={menuId}
        onClick={popover.toggle}
      >
        <ListFilter size={16} aria-hidden="true" />
        Add Filter
        <ChevronDown size={16} aria-hidden="true" />
      </button>
      {popover.isOpen ? (
        <div
          ref={popover.menuRef}
          className={popover.menuClassName}
          id={menuId}
          role="group"
          aria-label="Available filters"
        >
          {filters.map((filter) => (
            <label key={filter.key} className="filter-menu-item filter-menu-check">
              <input type="checkbox" checked={isSelected(filter.key)} onChange={() => onToggle(filter)} />
              {filter.label}
            </label>
          ))}
        </div>
      ) : null}
    </div>
  )
}

function initialOpenKeys(filters: readonly FilterDefinition[], values: FilterValues): string[] {
  const filledKeys = filters.filter((filter) => hasFilterValue(filter, values)).map((filter) => filter.key)
  if (filledKeys.length > 0) {
    return filledKeys
  }
  return filters.length > 0 ? [filters[0].key] : []
}
