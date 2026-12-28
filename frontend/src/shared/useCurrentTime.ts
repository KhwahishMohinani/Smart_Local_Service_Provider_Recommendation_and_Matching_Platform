import { useEffect, useState } from 'react'

const REFRESH_MS = 60_000

export function useCurrentTime(): Date {
  const [now, setNow] = useState(() => new Date())

  useEffect(() => {
    const timer = window.setInterval(() => setNow(new Date()), REFRESH_MS)
    return () => window.clearInterval(timer)
  }, [])

  return now
}
