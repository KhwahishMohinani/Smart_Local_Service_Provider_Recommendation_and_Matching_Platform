import { Navigate, Outlet } from 'react-router-dom'
import { useAuth } from './useAuth'

export function ProviderRoute() {
  const { user } = useAuth()

  if (user?.role !== 'Provider') {
    return <Navigate to="/dashboard" replace />
  }

  return <Outlet />
}
