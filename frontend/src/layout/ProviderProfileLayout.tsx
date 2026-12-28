import { useEffect } from 'react'
import { Navigate, Outlet, useBlocker, useLocation, useOutletContext } from 'react-router-dom'
import { useAuth } from '../auth/useAuth'
import { useProviderWorkspace, type ProviderWorkspace } from '../providers/useProviderWorkspace'
import { PERSONAL_DETAILS_SECTION, isProfileSectionId } from '../providers/providerSetup'

export function ProviderProfileLayout() {
  const { token } = useAuth()
  const workspace = useProviderWorkspace(token ?? '')
  const hasUnsavedChanges =
    workspace.personal.hasChanges || workspace.details.hasChanges || workspace.identity.hasChanges
  const blocker = useBlocker(hasUnsavedChanges)

  useEffect(() => {
    if (blocker.state !== 'blocked') {
      return
    }

    const leave = window.confirm(
      'You have unsaved partner profile changes. Leave this page without saving?',
    )
    if (leave) {
      blocker.proceed()
    } else {
      blocker.reset()
    }
  }, [blocker])

  if (!token) {
    return null
  }

  return <Outlet context={workspace} />
}

export function ProviderProfileIndexRedirect() {
  const location = useLocation()
  const { details, isLoading } = useOutletContext<ProviderProfileOutletContext>()
  const hashSection = location.hash.replace('#', '')

  if (hashSection === 'verification') {
    return <Navigate to="/profile/rate-card" replace />
  }

  if (hashSection === PERSONAL_DETAILS_SECTION.id || isProfileSectionId(hashSection)) {
    return <Navigate to={`/profile/${hashSection}`} replace />
  }

  if (isLoading) {
    return (
      <section className="workspace-card">
        <p>Loading provider profile...</p>
      </section>
    )
  }

  const section = details.profile?.verificationStatus === 'Verified' ? PERSONAL_DETAILS_SECTION.id : 'business'
  return <Navigate to={`/profile/${section}`} replace />
}

export type ProviderProfileOutletContext = ProviderWorkspace
