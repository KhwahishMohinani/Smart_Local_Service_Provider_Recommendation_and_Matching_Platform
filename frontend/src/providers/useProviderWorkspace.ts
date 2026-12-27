import { useAccountProfile } from '../auth/useAccountProfile'
import { useActionRunner } from './useActionRunner'
import { useIdentityProof } from './useIdentityProof'
import { useProviderProfile } from './useProviderProfile'
import { useReviewConfirmation } from './useReviewConfirmation'
import { useServiceSelection } from './useServiceSelection'

export function useProviderWorkspace(token: string) {
  const actions = useActionRunner()
  const review = useReviewConfirmation()
  const details = useProviderProfile(token, actions)
  const personal = useAccountProfile(details.profile?.revision?.fullName ?? null)
  const identity = useIdentityProof(token, details.profile, details.setProfile, actions)
  const services = useServiceSelection(token, details.profile, details.setProfile, actions, review)

  return {
    actions,
    review,
    personal,
    details,
    identity,
    services,
    isLoading: details.isLoading || services.isLoading,
  }
}

export type ProviderWorkspace = ReturnType<typeof useProviderWorkspace>
