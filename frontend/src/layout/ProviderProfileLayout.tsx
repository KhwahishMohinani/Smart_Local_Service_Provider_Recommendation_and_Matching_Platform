import { Navigate, Outlet, useLocation } from 'react-router-dom'
import { useAuth } from '../auth/useAuth'
import { useProviderWorkspace, type ProviderWorkspace } from '../providers/useProviderWorkspace'
import { isProfileSectionId } from '../providers/providerSetup'

export function ProviderProfileLayout() {
  const { token } = useAuth()
  const workspace = useProviderWorkspace(token ?? '')

  if (!token) {
    return null
  }

  return <Outlet context={workspace} />
}

export function ProviderProfileIndexRedirect() {
  const location = useLocation()
  const hashSection = location.hash.replace('#', '')
  const section = hashSection === 'verification'
    ? 'rate-card'
    : isProfileSectionId(hashSection)
      ? hashSection
      : 'business'

  return <Navigate to={`/profile/${section}`} replace />
}

export type ProviderProfileOutletContext = ProviderWorkspace
