import { useAuth } from '../auth/useAuth'

const ROLE_COPY: Record<string, string> = {
  Customer: 'You can request services, review recommendations, and manage bookings.',
  Provider: 'You can manage your services, availability, and incoming booking requests.',
  Admin: 'You can verify providers, manage the catalogue, and review platform activity.',
}

export function DashboardPage() {
  const { user, logout } = useAuth()

  if (!user) {
    return null
  }

  return (
    <main className="dashboard-shell">
      <header className="dashboard-header">
        <div>
          <p className="eyebrow">Smart Local Service</p>
          <h1>Welcome, {user.fullName}</h1>
        </div>
        <button type="button" className="secondary-button" onClick={logout}>
          Sign out
        </button>
      </header>

      <section className="dashboard-card">
        <p className="role-pill">{user.role}</p>
        <p>{ROLE_COPY[user.role]}</p>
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
    </main>
  )
}
