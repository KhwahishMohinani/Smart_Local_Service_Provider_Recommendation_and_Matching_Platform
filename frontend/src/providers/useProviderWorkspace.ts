import { useActionRunner } from './useActionRunner'
import { useIdentityProof } from './useIdentityProof'
import { useProviderProfile } from './useProviderProfile'
import { useServiceSelection } from './useServiceSelection'

export function useProviderWorkspace(token: string) {
  const actions = useActionRunner()
  const details = useProviderProfile(token, actions)
  const identity = useIdentityProof(token, details.profile, details.setProfile, actions)
  const services = useServiceSelection(token, details.profile, details.setProfile, actions)

  return {
    actions,
    details,
    identity,
    services,
    isLoading: details.isLoading || services.isLoading,
  }
}

export type ProviderWorkspace = ReturnType<typeof useProviderWorkspace>
