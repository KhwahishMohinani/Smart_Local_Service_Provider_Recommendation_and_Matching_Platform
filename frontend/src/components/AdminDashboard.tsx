import { Link } from 'react-router-dom'
import { useAuth } from '../auth/useAuth'

export function AdminDashboard() {
  const { user } = useAuth()

  if (!user) {
    return null
  }

  return (
    <div className="workspace-page">
      <section className="workspace-hero">
        <div>
          <h1>Welcome, {user.fullName}</h1>
          <p>Manage service providers and keep the service catalogue up to date.</p>
        </div>
      </section>

      <div className="dashboard-grid">
        <section className="workspace-card">
          <p className="role-pill">Admin</p>
          <h2>Service providers</h2>
          <p>Review every provider, open a profile, then approve, reject, or suspend.</p>
          <Link className="primary-link" to="/providers">
            Open service providers
          </Link>
        </section>

        <section className="workspace-card">
          <p className="role-pill">Admin</p>
          <h2>Services</h2>
          <p>Keep published catalogue services and customer prices current.</p>
          <Link className="primary-link" to="/catalogue">
            Open services
          </Link>
        </section>

        <section className="workspace-card">
          <p className="role-pill">Admin</p>
          <h2>Unpaid jobs</h2>
          <p>Unblock a customer if a completed job was paid offline but never marked received.</p>
          <Link className="primary-link" to="/unpaid-jobs">
            Open unpaid jobs
          </Link>
        </section>
      </div>
    </div>
  )
}
