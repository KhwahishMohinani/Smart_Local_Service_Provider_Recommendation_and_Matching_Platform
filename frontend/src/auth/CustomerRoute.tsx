import { Navigate, Outlet } from 'react-router-dom'
import { useAuth } from './useAuth'

export function CustomerRoute() {
  const { user } = useAuth()

  if (user?.role !== 'Customer') {
    return <Navigate to="/dashboard" replace />
  }

  return <Outlet />
}
