import { useCallback, useEffect, useRef, useState, type Dispatch, type SetStateAction } from 'react'

type RefreshInterval<T> = number | ((data: T | null) => number | undefined)

/**
 * Runs `load` whenever it changes and tracks the result, error and loading state.
 * Pass a memoised `load` (useCallback/useMemo), or null to skip loading.
 * `refreshMs` optionally reloads on a timer, either always or depending on the current data.
 * `isLoading` covers only the first load; `reload` refreshes in the background.
 */
export function useAsyncData<T>(
  load: (() => Promise<T>) | null,
  fallbackError: string,
  refreshMs?: RefreshInterval<T>,
) {
  const [data, setDataState] = useState<T | null>(null)
  const [error, setError] = useState('')
  const [isLoading, setIsLoading] = useState(true)
  const latestRequest = useRef(0)
  const isMounted = useRef(false)
  const isFetching = useRef(false)

  const reload = useCallback(() => {
    if (!load) {
      return Promise.resolve()
    }

    const requestId = ++latestRequest.current
    const isCurrent = () => isMounted.current && requestId === latestRequest.current
    isFetching.current = true

    return load()
      .then((loadedData) => {
        if (isCurrent()) {
          setDataState(loadedData)
          setError('')
        }
      })
      .catch((loadError: unknown) => {
        if (isCurrent()) {
          setError(loadError instanceof Error ? loadError.message : fallbackError)
        }
      })
      .finally(() => {
        if (requestId === latestRequest.current) {
          isFetching.current = false
        }
        if (isMounted.current) {
          setIsLoading(false)
        }
      })
  }, [load, fallbackError])

  useEffect(() => {
    if (!load) {
      return
    }

    isMounted.current = true
    void reload()
    return () => {
      isMounted.current = false
      isFetching.current = false
      latestRequest.current += 1
    }
  }, [load, reload])

  const interval = typeof refreshMs === 'function' ? refreshMs(data) : refreshMs

  useEffect(() => {
    if (!load || !interval) {
      return
    }

    const timer = window.setInterval(() => {
      if (!isFetching.current) {
        void reload()
      }
    }, interval)
    return () => window.clearInterval(timer)
  }, [load, reload, interval])

  // A local update wins over any load that started before it.
  const setData = useCallback<Dispatch<SetStateAction<T | null>>>((next) => {
    latestRequest.current += 1
    isFetching.current = false
    setDataState(next)
  }, [])

  return { data, setData, error, isLoading, reload }
}
