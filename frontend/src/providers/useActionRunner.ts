import { useState } from 'react'

export function useActionRunner() {
  const [error, setError] = useState('')
  const [statusMessage, setStatusMessage] = useState('')
  const [isSaving, setIsSaving] = useState(false)

  async function runAction(action: () => Promise<string>): Promise<boolean> {
    setError('')
    setStatusMessage('')
    setIsSaving(true)

    try {
      setStatusMessage(await action())
      return true
    } catch (actionError) {
      setError(toErrorMessage(actionError, 'The request could not be completed.'))
      return false
    } finally {
      setIsSaving(false)
    }
  }

  function clearMessages() {
    setError('')
    setStatusMessage('')
  }

  return { error, setError, statusMessage, isSaving, runAction, clearMessages }
}

export type ActionRunner = ReturnType<typeof useActionRunner>

export function toErrorMessage(error: unknown, fallback: string): string {
  return error instanceof Error ? error.message : fallback
}
