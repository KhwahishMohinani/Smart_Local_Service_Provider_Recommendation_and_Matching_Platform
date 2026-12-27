import { useCallback, useEffect, useMemo, useState } from 'react'
import { useLocation, useSearchParams } from 'react-router-dom'
import type { AdminListQuery, PagedList } from '../api/adminDirectoryApi'
import {
  isValidFilterDate,
  MAX_FILTER_TEXT_LENGTH,
  rangeKeys,
  type FilterDefinition,
} from '../components/filters/tableFilters'

export type AdminListLoader<T> = (token: string, query: AdminListQuery) => Promise<PagedList<T>>

interface LoadOutcome<T> {
  query: AdminListQuery
  list: PagedList<T> | null
  error: string
}

export function useAdminList<T>(
  token: string | null,
  loadList: AdminListLoader<T>,
  filters: readonly FilterDefinition[],
  fallbackError: string,
) {
  const [searchParams, setSearchParams] = useSearchParams()
  const { state } = useLocation()
  const [outcome, setOutcome] = useState<LoadOutcome<T> | null>(null)

  const query = useMemo<AdminListQuery>(
    () => ({
      filters: readFilters(searchParams, filters),
      customerId: searchParams.get('customerId') ?? '',
      page: parsePage(searchParams.get('page')),
    }),
    [searchParams, filters],
  )

  useEffect(() => {
    if (!token) {
      return
    }

    let isCurrent = true
    loadList(token, query).then(
      (list) => {
        if (isCurrent) {
          setOutcome({ query, list, error: '' })
        }
      },
      (loadError: unknown) => {
        if (isCurrent) {
          setOutcome({ query, list: null, error: loadError instanceof Error ? loadError.message : fallbackError })
        }
      },
    )
    return () => {
      isCurrent = false
    }
  }, [token, loadList, query, fallbackError])

  const updateFilters = useCallback(
    (changes: Record<string, string>) => {
      const isTyping = filters.some((filter) => filter.type === 'text' && changes[filter.key])
      setSearchParams(
        (current) => {
          const next = new URLSearchParams(current)
          for (const [key, value] of Object.entries(changes)) {
            if (value) {
              next.set(key, value)
            } else {
              next.delete(key)
            }
          }
          next.delete('page')
          return next
        },
        { replace: isTyping, state },
      )
    },
    [filters, setSearchParams, state],
  )

  const clearFilters = useCallback(() => {
    setSearchParams(new URLSearchParams(), { state })
  }, [setSearchParams, state])

  const goToPage = useCallback(
    (nextPage: number) => {
      setSearchParams(
        (current) => {
          const next = new URLSearchParams(current)
          next.set('page', String(nextPage))
          return next
        },
        { state },
      )
    },
    [setSearchParams, state],
  )

  const current = outcome?.query === query ? outcome : null
  return {
    query,
    list: current?.list ?? null,
    error: current?.error ?? '',
    isLoading: current === null,
    updateFilters,
    clearFilters,
    goToPage,
  }
}

function readFilters(params: URLSearchParams, filters: readonly FilterDefinition[]): Record<string, string> {
  const values: Record<string, string> = {}
  const read = (key: string) => (params.get(key) ?? '').trim()

  for (const filter of filters) {
    if (filter.type === 'dateRange') {
      const { from, to } = rangeKeys(filter.key)
      const start = read(from)
      const end = read(to)
      const hasStart = isValidFilterDate(start)
      const hasEnd = isValidFilterDate(end)
      if (hasStart) {
        values[from] = start
      }
      if (hasEnd && !(hasStart && end < start)) {
        values[to] = end
      }
      continue
    }

    const value = read(filter.key)
    if (filter.type === 'select') {
      if (filter.options.some((option) => option.value === value)) {
        values[filter.key] = value
      }
    } else if (value) {
      values[filter.key] = value.slice(0, MAX_FILTER_TEXT_LENGTH)
    }
  }

  return values
}

function parsePage(value: string | null): number {
  const page = Number(value)
  return Number.isInteger(page) && page >= 1 && page <= 1_000_000 ? page : 1
}
