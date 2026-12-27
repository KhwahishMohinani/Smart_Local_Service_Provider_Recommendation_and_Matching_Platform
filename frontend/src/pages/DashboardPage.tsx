import { AdminDashboard } from '../components/AdminDashboard'
import { CustomerDashboard } from '../components/CustomerDashboard'
import { ProviderDashboard } from '../components/ProviderDashboard'
import { useAuth } from '../auth/useAuth'

export function DashboardPage() {
  const { user, token } = useAuth()

  if (!user || !token) {
    return null
  }

  if (user.role === 'Provider') {
    return <ProviderDashboard />
  }

  if (user.role === 'Admin') {
    return <AdminDashboard />
  }

  return <CustomerDashboard />
}
