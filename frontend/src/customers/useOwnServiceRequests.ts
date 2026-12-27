import { useMemo } from 'react'
import { getOwnServiceRequests, type ServiceRequest } from '../api/serviceRequestApi'
import { useAsyncData } from '../shared/useAsyncData'
import { useRefreshUnpaidJobOnChange } from './useHasUnpaidCompletedBooking'

export function useOwnServiceRequests(
  token: string | null,
  refreshMs?: (requests: ServiceRequest[] | null) => number | undefined,
) {
  const loadRequests = useMemo(() => (token ? () => getOwnServiceRequests(token) : null), [token])
  const { data, error, isLoading, reload } = useAsyncData(loadRequests, 'Unable to load your requests.', refreshMs)
  useRefreshUnpaidJobOnChange(data)

  return { requests: data ?? [], error, isLoading, refresh: reload }
}
