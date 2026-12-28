import { AdminCataloguePanel, type CatalogueSection } from '../components/AdminCataloguePanel'
import { useAuth } from '../auth/useAuth'

export function AdminCataloguePage({ section }: { section: CatalogueSection }) {
  const { token } = useAuth()

  if (!token) {
    return null
  }

  return (
    <div className="workspace-page">
      <AdminCataloguePanel token={token} section={section} />
    </div>
  )
}
