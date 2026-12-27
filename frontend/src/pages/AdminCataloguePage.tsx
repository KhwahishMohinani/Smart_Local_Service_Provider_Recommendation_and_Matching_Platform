import { AdminCataloguePanel } from '../components/AdminCataloguePanel'
import { useAuth } from '../auth/useAuth'

export function AdminCataloguePage() {
  const { token } = useAuth()

  if (!token) {
    return null
  }

  return (
    <div className="workspace-page">
      <section className="workspace-hero">
        <div>
          <p className="eyebrow">Admin</p>
          <h1>Services</h1>
          <p>Review published catalogue services, then add, edit, or delete jobs providers can offer.</p>
        </div>
      </section>

      <AdminCataloguePanel token={token} />
    </div>
  )
}
