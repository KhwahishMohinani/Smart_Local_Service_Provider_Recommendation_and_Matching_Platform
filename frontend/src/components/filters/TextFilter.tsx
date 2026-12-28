import { useEffect, useRef, useState } from 'react'
import { MAX_FILTER_TEXT_LENGTH } from './tableFilters'

interface TextFilterProps {
  label: string
  value: string
  delayMs: number
  onChange: (value: string) => void
}

export function TextFilter({ label, value, delayMs, onChange }: TextFilterProps) {
  const [draft, setDraft] = useState(value)
  const [appliedValue, setAppliedValue] = useState(value)
  const [submittedValue, setSubmittedValue] = useState(value)
  const onChangeRef = useRef(onChange)

  useEffect(() => {
    onChangeRef.current = onChange
  })

  if (value !== appliedValue) {
    setAppliedValue(value)
    if (value !== submittedValue) {
      setDraft(value)
      setSubmittedValue(value)
    }
  }

  useEffect(() => {
    const nextValue = draft.trim()
    if (delayMs === 0 || nextValue === value) {
      return
    }

    const timer = window.setTimeout(() => {
      setSubmittedValue(nextValue)
      onChangeRef.current(nextValue)
    }, delayMs)
    return () => window.clearTimeout(timer)
  }, [draft, value, delayMs])

  return (
    <input
      className="filter-control filter-text"
      type="search"
      aria-label={`Search in ${label}`}
      placeholder={`Search in ${label}`}
      maxLength={MAX_FILTER_TEXT_LENGTH}
      value={draft}
      onChange={(event) => {
        const nextDraft = event.target.value
        setDraft(nextDraft)
        if (delayMs === 0) {
          setSubmittedValue(nextDraft.trim())
          onChange(nextDraft.trim())
        }
      }}
    />
  )
}
