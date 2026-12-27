import { useCallback, useEffect, useState } from 'react'
import { getOwnServiceRequests, type ServiceRequest } from '../api/serviceRequestApi'

export function useOwnServiceRequests(token: string | null) {
  const [requests, setRequests] = useState<ServiceRequest[]>([])
  const [error, setError] = useState('')
  const [isLoading, setIsLoading] = useState(true)

  useEffect(() => {
    if (!token) {
      return
    }

    let isMounted = true

    getOwnServiceRequests(token)
      .then((loadedRequests) => {
        if (isMounted) {
          setRequests(loadedRequests)
        }
      })
      .catch((loadError: unknown) => {
        if (isMounted) {
          setError(loadError instanceof Error ? loadError.message : 'Unable to load your requests.')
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
  }, [token])

  const refresh = useCallback(async () => {
    if (!token) {
      return
    }

    setRequests(await getOwnServiceRequests(token))
  }, [token])

  return { requests, error, isLoading, refresh }
}
