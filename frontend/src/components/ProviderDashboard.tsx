import { Link } from 'react-router-dom'
import { useAuth } from '../auth/useAuth'
import { ProviderWorkDashboard } from '../dashboard/provider/ProviderWorkDashboard'
import { formatStatus } from '../providers/formatStatus'
import {
  getCompletedSetupCount,
  getNextSetupPath,
  getProviderSetupSteps,
} from '../providers/providerSetup'
import { useActionRunner } from '../providers/useActionRunner'
import { useProviderProfile } from '../providers/useProviderProfile'
import { formatAverageRatingLabel } from '../shared/formatAverageRating'
import { ProviderReviewBanner } from './ProviderReviewBanner'

export function ProviderDashboard() {
  const { user, token } = useAuth()
  const actions = useActionRunner()
  const { profile, isLoading, submitVerification, discardRevision } = useProviderProfile(token ?? '', actions)

  if (!user || !token) {
    return null
  }

  if (isLoading) {
    return (
      <section className="workspace-card">
        <p>Loading provider dashboard...</p>
      </section>
    )
  }

  const reviewBanner = (
    <>
      <ProviderReviewBanner
        profile={profile}
        isSaving={actions.isSaving}
        onSubmit={() => void submitVerification()}
        onDiscard={discardRevision}
        showProfileLink
      />
      {actions.statusMessage ? <p className="status-message" role="status">{actions.statusMessage}</p> : null}
    </>
  )

  if (profile?.verificationStatus === 'Verified') {
    return (
      <ProviderWorkDashboard
        token={token}
        fullName={user.fullName}
        profile={profile}
        notice={
          <>
            {reviewBanner}
            {actions.error ? <p className="form-error" role="alert">{actions.error}</p> : null}
          </>
        }
      />
    )
  }

  const steps = getProviderSetupSteps(profile)
  const completedCount = getCompletedSetupCount(steps)
  const nextPath = getNextSetupPath(steps)
  const progressPercent = Math.round((completedCount / steps.length) * 100)

  return (
    <div className="workspace-page">
      <section className="workspace-hero">
        <div>
          <h1>Welcome, {user.fullName}</h1>
          <p>Complete your partner profile so customers can discover and book your services.</p>
        </div>
      </section>

      {reviewBanner}

      <div className="dashboard-grid">
        <section className="workspace-card">
          <div className="section-heading">
            <div>
              <p className="role-pill">Provider setup</p>
              <h2>
                {completedCount} of {steps.length} steps completed
              </h2>
            </div>
            <Link className="primary-link" to={nextPath}>
              {completedCount === steps.length ? 'Review profile' : 'Continue setup'}
            </Link>
          </div>
          <div className="progress-track" aria-hidden="true">
            <div className="progress-fill" style={{ width: `${progressPercent}%` }} />
          </div>

          <ol className="setup-steps">
            {steps.map((step, index) => (
              <li key={step.id} className={step.isComplete ? 'setup-step setup-step-complete' : 'setup-step'}>
                <span className="setup-step-index">{String(index + 1).padStart(2, '0')}</span>
                <div>
                  <div className="section-heading">
                    <h3>{step.title}</h3>
                    <span className="status-pill">{step.statusLabel}</span>
                  </div>
                  <p>{step.description}</p>
                  <Link to={step.href}>{step.isComplete ? 'Review' : 'Continue'}</Link>
                </div>
              </li>
            ))}
          </ol>
        </section>

        <aside className="dashboard-side">
          <section className="workspace-card">
            <h2>Your profile status</h2>
            <p className="status-pill">{formatStatus(profile?.verificationStatus)}</p>
            <p>
              {profile
                ? `${profile.businessName} · ${profile.services.length} services`
                : 'Save your business details to start onboarding.'}
            </p>
            {profile ? <p>Average rating: {formatAverageRatingLabel(profile.averageRating)}</p> : null}
            <Link className="secondary-link" to="/profile">
              View profile
            </Link>
          </section>

          <section className="workspace-card">
            <h2>Requests and jobs</h2>
            <p>Respond to incoming requests before their timer runs out, then manage accepted work from My jobs.</p>
            <div className="action-row">
              <Link className="primary-link" to="/offers">
                Incoming requests
              </Link>
              <Link className="secondary-link" to="/availability/weekly">
                Set availability
              </Link>
            </div>
          </section>

          <section className="workspace-card">
            <h2>What happens next?</h2>
            <ol className="next-steps">
              <li>Complete business details, location, identity proof, and services.</li>
              <li>Accept the published rate card, then submit for verification.</li>
              <li>Set your working hours. Once approved, matching requests are offered to you automatically.</li>
            </ol>
          </section>
        </aside>
      </div>

      {actions.error ? <p className="form-error" role="alert">{actions.error}</p> : null}
    </div>
  )
}
