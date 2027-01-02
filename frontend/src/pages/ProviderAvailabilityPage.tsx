import { useMemo, useState } from 'react'
import {
  addOwnTimeOff,
  getOwnAvailability,
  removeOwnTimeOff,
  saveOwnWorkingHours,
  type ProviderAvailability,
} from '../api/availabilityApi'
import { useAuth } from '../auth/useAuth'
import { TimeOffSection } from '../components/TimeOffSection'
import { WeeklyAvailabilitySection } from '../components/WeeklyAvailabilitySection'
import { useAsyncData } from '../shared/useAsyncData'
import { useToast } from '../toast/useToast'

export type AvailabilitySection = 'weekly' | 'time-off'

export function ProviderAvailabilityPage({ section }: { section: AvailabilitySection }) {
  const { token } = useAuth()
  const loadAvailability = useMemo(() => (token ? () => getOwnAvailability(token) : null), [token])
  const {
    data: availability,
    setData: setAvailability,
    error: loadError,
    isLoading,
    reload,
  } = useAsyncData(loadAvailability, 'Unable to load your availability.')
  const { showSuccess, showError } = useToast()
  const [error, setError] = useState('')
  const [isSaving, setIsSaving] = useState(false)
  const [isRetrying, setIsRetrying] = useState(false)

  if (!token) {
    return null
  }

  async function run(
    action: () => Promise<ProviderAvailability>,
    successMessage: string,
    keepErrorInDialog = false,
  ) {
    if (!availability) {
      return null
    }

    setError('')
    setIsSaving(true)

    try {
      const saved = await action()
      setAvailability(saved)
      showSuccess(successMessage)
      return saved
    } catch (saveError) {
      const message = saveError instanceof Error ? saveError.message : 'Your availability could not be saved.'
      if (keepErrorInDialog) {
        setError(message)
      } else {
        showError(message)
      }
      return null
    } finally {
      setIsSaving(false)
    }
  }

  async function retryLoad() {
    setIsRetrying(true)
    await reload()
    setIsRetrying(false)
  }

  function clearMessages() {
    setError('')
  }

  if (isLoading) {
    return (
      <section className="workspace-card">
        <p>Loading availability...</p>
      </section>
    )
  }

  return (
    <div className="workspace-page">
      <section className="workspace-hero">
        <div>
          <h1>{section === 'weekly' ? 'Weekly availability' : 'Time off'}</h1>
          <p>
            Customers book one-hour slots that start on the hour. You only receive requests for slots that fit
            inside your working hours and do not clash with time off or another job.
          </p>
        </div>
      </section>

      {!availability ? (
        <section className="workspace-card">
          <p className="form-error" role="alert">{loadError || 'Unable to load your availability.'}</p>
          <div className="action-row">
            <button type="button" disabled={isRetrying} onClick={() => void retryLoad()}>
              {isRetrying ? 'Retrying...' : 'Retry'}
            </button>
          </div>
        </section>
      ) : section === 'weekly' ? (
        <WeeklyAvailabilitySection
          workingHours={availability.workingHours}
          isSaving={isSaving}
          onSave={async (workingHours) =>
            (await run(() => saveOwnWorkingHours(token, workingHours), 'Working hours saved.'))?.workingHours ?? null
          }
        />
      ) : (
        <TimeOffSection
          timeOff={availability.timeOff}
          isSaving={isSaving}
          error={error}
          onAdd={async (form) =>
            (await run(
              () =>
                addOwnTimeOff(token, {
                  startsAt: `${form.startsAt}:00`,
                  endsAt: `${form.endsAt}:00`,
                  reason: form.reason,
                }),
              'Time off added.',
              true,
            )) !== null
          }
          onRemove={async (timeOffId) =>
            (await run(() => removeOwnTimeOff(token, timeOffId), 'Time off removed.')) !== null
          }
          onClearMessages={clearMessages}
        />
      )}
    </div>
  )
}
