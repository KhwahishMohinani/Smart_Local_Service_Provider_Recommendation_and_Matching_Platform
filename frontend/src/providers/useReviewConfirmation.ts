import { useCallback, useRef, useState } from 'react'
import type { ProviderProfile } from '../api/providerApi'
import { getReviewWarning } from './providerReview'

export function useReviewConfirmation() {
  const [warning, setWarning] = useState<string | null>(null)
  const resolveRef = useRef<((confirmed: boolean) => void) | null>(null)

  function confirmReview(profile: ProviderProfile | null): Promise<boolean> {
    const message = getReviewWarning(profile)
    if (!message) {
      return Promise.resolve(true)
    }

    resolveRef.current?.(false)
    setWarning(message)
    return new Promise((resolve) => {
      resolveRef.current = resolve
    })
  }

  const settle = useCallback((confirmed: boolean) => {
    resolveRef.current?.(confirmed)
    resolveRef.current = null
    setWarning(null)
  }, [])

  const confirm = useCallback(() => settle(true), [settle])
  const cancel = useCallback(() => settle(false), [settle])

  return { warning, confirmReview, confirm, cancel }
}

export type ReviewConfirmation = ReturnType<typeof useReviewConfirmation>
