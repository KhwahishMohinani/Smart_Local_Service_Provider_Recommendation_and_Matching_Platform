import { AdminProvidersPanel } from '../components/AdminProvidersPanel'
import { useAuth } from '../auth/useAuth'

export function AdminProvidersPage() {
  const { token } = useAuth()

  if (!token) {
    return null
  }

  return (
    <div className="workspace-page">
      <section className="workspace-hero">
        <div>
          <p className="eyebrow">Admin</p>
          <h1>Service providers</h1>
          <p>Review every registered provider, including status, location, and offered services.</p>
        </div>
      </section>

      <AdminProvidersPanel token={token} />
    </div>
  )
}
