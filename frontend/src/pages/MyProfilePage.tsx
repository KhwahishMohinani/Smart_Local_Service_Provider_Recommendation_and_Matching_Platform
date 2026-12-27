import { Navigate } from 'react-router-dom'
import { useAuth } from '../auth/useAuth'
import { AccountProfileForm } from '../components/AccountProfileForm'
import { PERSONAL_DETAILS_SECTION } from '../providers/providerSetup'

export function MyProfilePage() {
  const { user } = useAuth()

  if (!user) {
    return null
  }

  if (user.role === 'Provider') {
    return <Navigate to={PERSONAL_DETAILS_SECTION.path} replace />
  }

  return (
    <div className="workspace-page">
      <section className="workspace-hero">
        <div>
          <h1>My profile</h1>
          <p>View your account details and update your name.</p>
        </div>
      </section>

      <section className="workspace-card account-profile-card">
        <AccountProfileForm />
      </section>
    </div>
  )
}
