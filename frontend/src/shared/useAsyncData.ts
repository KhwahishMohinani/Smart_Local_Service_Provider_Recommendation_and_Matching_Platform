import { useEffect, useState } from 'react'

/**
 * Runs `load` whenever it changes and tracks the result, error and loading state.
 * Pass a memoised `load` (useCallback/useMemo), or null to skip loading.
 */
export function useAsyncData<T>(load: (() => Promise<T>) | null, fallbackError: string) {
  const [data, setData] = useState<T | null>(null)
  const [error, setError] = useState('')
  const [isLoading, setIsLoading] = useState(true)

  useEffect(() => {
    if (!load) {
      return
    }

    let isMounted = true

    load()
      .then((loadedData) => {
        if (isMounted) {
          setData(loadedData)
        }
      })
      .catch((loadError: unknown) => {
        if (isMounted) {
          setError(loadError instanceof Error ? loadError.message : fallbackError)
        }
      })
      .finally(() => {
        if (isMounted) {
          setIsLoading(false)
        }
      })

    return () => {
      isMounted = false
    }
  }, [load, fallbackError])

  return { data, setData, error, isLoading }
}
