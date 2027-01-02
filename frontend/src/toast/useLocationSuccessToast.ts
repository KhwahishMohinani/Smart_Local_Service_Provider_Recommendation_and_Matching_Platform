import { useEffect } from 'react'
import { useLocation, useNavigate } from 'react-router-dom'
import { useToast } from './useToast'

const consumedLocationToasts = new Set<string>()

export function useLocationSuccessToast() {
  const location = useLocation()
  const navigate = useNavigate()
  const { showSuccess } = useToast()

  useEffect(() => {
    const state = location.state as Record<string, unknown> | null
    const message = typeof state?.statusMessage === 'string' ? state.statusMessage : ''
    if (!message) {
      return
    }

    const key = `${location.key}:${message}`
    if (!consumedLocationToasts.has(key)) {
      consumedLocationToasts.add(key)
      showSuccess(message)
    }

    const nextState = { ...state }
    delete nextState.statusMessage
    navigate(`${location.pathname}${location.search}${location.hash}`, {
      replace: true,
      state: Object.keys(nextState).length > 0 ? nextState : null,
    })
  }, [location, navigate, showSuccess])
}
