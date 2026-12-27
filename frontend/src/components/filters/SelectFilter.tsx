import { ChevronDown } from 'lucide-react'
import { useId, type KeyboardEvent } from 'react'
import type { FilterOption } from './tableFilters'
import { usePopover } from './usePopover'

interface SelectFilterProps {
  label: string
  options: readonly FilterOption[]
  value: string
  onChange: (value: string) => void
}

export function SelectFilter({ label, options, value, onChange }: SelectFilterProps) {
  const popover = usePopover()
  const menuId = useId()
  const selected = options.find((option) => option.value === value)
  const placeholder = `Select ${label}`

  function choose(nextValue: string) {
    onChange(nextValue)
    popover.close()
  }

  return (
    <div className="filter-popover" ref={popover.containerRef} onBlur={popover.handleBlur}>
      <button
        ref={popover.triggerRef}
        type="button"
        className={selected ? 'filter-control filter-select' : 'filter-control filter-select is-placeholder'}
        aria-label={selected ? `${label}: ${selected.label}` : placeholder}
        aria-expanded={popover.isOpen}
        aria-controls={menuId}
        onClick={popover.toggle}
      >
        <span>{selected ? selected.label : placeholder}</span>
        <ChevronDown size={16} aria-hidden="true" />
      </button>
      {popover.isOpen ? (
        <div
          ref={popover.menuRef}
          className={popover.menuClassName}
          id={menuId}
          role="group"
          aria-label={label}
          onKeyDown={moveFocusWithArrows}
        >
          {selected ? (
            <button type="button" className="filter-menu-item filter-menu-reset" onClick={() => choose('')}>
              Any {label.toLowerCase()}
            </button>
          ) : null}
          {options.map((option) => (
            <button
              key={option.value}
              type="button"
              className="filter-menu-item"
              aria-pressed={option.value === value}
              onClick={() => choose(option.value)}
            >
              {option.label}
            </button>
          ))}
        </div>
      ) : null}
    </div>
  )
}

function moveFocusWithArrows(event: KeyboardEvent<HTMLDivElement>) {
  if (event.key !== 'ArrowDown' && event.key !== 'ArrowUp') {
    return
  }

  const items = Array.from(event.currentTarget.querySelectorAll('button'))
  const index = items.indexOf(document.activeElement as HTMLButtonElement)
  const step = event.key === 'ArrowDown' ? 1 : -1
  items[(index + step + items.length) % items.length]?.focus()
  event.preventDefault()
}
