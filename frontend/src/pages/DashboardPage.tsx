import { AdminDashboard } from '../components/AdminDashboard'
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

  return (
    <div className="workspace-page">
      <section className="workspace-hero">
        <div>
          <h1>Welcome, {user.fullName}</h1>
          <p>You can request services, review recommendations, and manage bookings.</p>
        </div>
      </section>

      <section className="workspace-card">
        <p className="role-pill">{user.role}</p>
        <dl className="account-details">
          <div>
            <dt>Email</dt>
            <dd>{user.email}</dd>
          </div>
          <div>
            <dt>Role</dt>
            <dd>{user.role}</dd>
          </div>
        </dl>
      </section>
    </div>
  )
}
