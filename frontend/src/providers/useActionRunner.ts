import { useState } from 'react'
import { useToast } from '../toast/useToast'

export function useActionRunner() {
  const { showSuccess, showError } = useToast()
  const [error, setError] = useState('')
  const [isSaving, setIsSaving] = useState(false)

  async function runAction(action: () => Promise<string>): Promise<boolean> {
    setError('')
    setIsSaving(true)

    try {
      showSuccess(await action())
      return true
    } catch (actionError) {
      showError(toErrorMessage(actionError, 'The request could not be completed.'))
      return false
    } finally {
      setIsSaving(false)
    }
  }

  function clearMessages() {
    setError('')
  }

  return { error, setError, isSaving, runAction, clearMessages }
}

export type ActionRunner = ReturnType<typeof useActionRunner>

export function toErrorMessage(error: unknown, fallback: string): string {
  return error instanceof Error ? error.message : fallback
}
