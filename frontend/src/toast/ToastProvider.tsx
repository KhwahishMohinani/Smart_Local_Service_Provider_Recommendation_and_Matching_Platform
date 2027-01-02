import { X } from 'lucide-react'
import { useCallback, useEffect, useMemo, useRef, useState, type ReactNode } from 'react'
import { ToastContext, type ToastTone } from './useToast'

interface ToastItem {
  id: number
  message: string
  tone: ToastTone
}

const TOAST_LIMIT = 3
const SUCCESS_TOAST_MS = 4000
const ERROR_TOAST_MS = 6500

export function ToastProvider({ children }: { children: ReactNode }) {
  const [toasts, setToasts] = useState<ToastItem[]>([])
  const nextId = useRef(1)
  const timers = useRef(new Map<number, number>())
  const latestToastRef = useRef<HTMLDivElement | null>(null)

  const dismiss = useCallback((id: number) => {
    const timer = timers.current.get(id)
    if (timer !== undefined) {
      window.clearTimeout(timer)
      timers.current.delete(id)
    }
    setToasts((current) => current.filter((toast) => toast.id !== id))
  }, [])

  const showToast = useCallback(
    (message: string, tone: ToastTone) => {
      const trimmed = message.trim()
      if (!trimmed) {
        return
      }

      const id = nextId.current
      nextId.current += 1

      setToasts((current) => {
        const next = [...current, { id, message: trimmed, tone }]
        const overflow = next.slice(0, Math.max(0, next.length - TOAST_LIMIT))
        for (const toast of overflow) {
          const timer = timers.current.get(toast.id)
          if (timer !== undefined) {
            window.clearTimeout(timer)
            timers.current.delete(toast.id)
          }
        }
        return next.slice(-TOAST_LIMIT)
      })

      const duration = tone === 'error' ? ERROR_TOAST_MS : SUCCESS_TOAST_MS
      timers.current.set(
        id,
        window.setTimeout(() => dismiss(id), duration),
      )
    },
    [dismiss],
  )

  useEffect(() => {
    const activeTimers = timers.current
    return () => {
      for (const timer of activeTimers.values()) {
        window.clearTimeout(timer)
      }
      activeTimers.clear()
    }
  }, [])

  const value = useMemo(
    () => ({
      showSuccess: (message: string) => showToast(message, 'success'),
      showError: (message: string) => showToast(message, 'error'),
      getLatestToast: () => latestToastRef.current,
    }),
    [showToast],
  )

  const latestToastId = toasts.at(-1)?.id

  return (
    <ToastContext.Provider value={value}>
      {children}
      <div className="toast-stack" aria-live="polite" aria-relevant="additions">
        {toasts.map((toast) => (
          <div
            key={toast.id}
            ref={toast.id === latestToastId ? latestToastRef : undefined}
            className={toast.tone === 'error' ? 'toast toast-error' : 'toast toast-success'}
            role={toast.tone === 'error' ? 'alert' : 'status'}
            tabIndex={-1}
          >
            <p>{toast.message}</p>
            <button
              type="button"
              className="toast-dismiss"
              aria-label="Dismiss notification"
              onClick={() => dismiss(toast.id)}
            >
              <X size={16} aria-hidden="true" />
            </button>
          </div>
        ))}
      </div>
    </ToastContext.Provider>
  )
}
