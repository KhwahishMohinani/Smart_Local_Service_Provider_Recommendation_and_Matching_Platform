import { useCallback, useMemo } from 'react'
import { getOwnServiceRequests } from '../api/serviceRequestApi'
import { useAsyncData } from '../shared/useAsyncData'

export function useOwnServiceRequests(token: string | null) {
  const loadRequests = useMemo(() => (token ? () => getOwnServiceRequests(token) : null), [token])
  const { data, setData, error, isLoading } = useAsyncData(loadRequests, 'Unable to load your requests.')

  const refresh = useCallback(async () => {
    if (!token) {
      return
    }

    setData(await getOwnServiceRequests(token))
  }, [token, setData])

  return { requests: data ?? [], error, isLoading, refresh }
}
