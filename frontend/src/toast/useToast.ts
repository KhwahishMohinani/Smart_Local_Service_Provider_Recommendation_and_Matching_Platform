import { createContext, useContext } from 'react'

export type ToastTone = 'success' | 'error'

export interface ToastContextValue {
  showSuccess: (message: string) => void
  showError: (message: string) => void
  getLatestToast: () => HTMLElement | null
}

export const ToastContext = createContext<ToastContextValue | undefined>(undefined)

export function useToast(): ToastContextValue {
  const context = useContext(ToastContext)
  if (!context) {
    throw new Error('useToast must be used within ToastProvider.')
  }

  return context
}
