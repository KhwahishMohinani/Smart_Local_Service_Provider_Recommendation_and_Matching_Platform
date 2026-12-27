import { useState } from 'react'
import {
  downloadOwnIdentityDocument,
  updateOwnProviderIdentity,
  type ProviderProfile,
} from '../api/providerApi'
import { openBlobInNewTab } from '../shared/openBlobInNewTab'
import { toEditableProfile } from './providerReview'
import { toErrorMessage, type ActionRunner } from './useActionRunner'

export function useIdentityProof(
  token: string,
  liveProfile: ProviderProfile | null,
  setProfile: (profile: ProviderProfile) => void,
  actions: ActionRunner,
) {
  const profile = liveProfile ? toEditableProfile(liveProfile) : null
  const savedDocumentType = profile?.identityDocumentType ?? ''
  const savedDocumentNumber = profile?.identityDocumentNumber ?? ''
  const [documentType, setDocumentType] = useState(savedDocumentType)
  const [documentNumber, setDocumentNumber] = useState(savedDocumentNumber)
  const [file, setFile] = useState<File | null>(null)
  const [syncedDocument, setSyncedDocument] = useState({ type: savedDocumentType, number: savedDocumentNumber })

  if (syncedDocument.type !== savedDocumentType || syncedDocument.number !== savedDocumentNumber) {
    setSyncedDocument({ type: savedDocumentType, number: savedDocumentNumber })
    setDocumentType(savedDocumentType)
    setDocumentNumber(savedDocumentNumber)
  }

  const hasChanges =
    documentType !== savedDocumentType || documentNumber.trim() !== savedDocumentNumber || file !== null
  const needsNewFile =
    Boolean(savedDocumentType) &&
    documentType !== savedDocumentType &&
    documentType !== liveProfile?.identityDocumentType

  async function save(): Promise<ProviderProfile | null> {
    let savedProfile: ProviderProfile | null = null
    await actions.runAction(async () => {
      const updatedProfile = await updateOwnProviderIdentity(token, { documentType, documentNumber, file })
      const editable = toEditableProfile(updatedProfile)
      setProfile(updatedProfile)
      setDocumentType(editable.identityDocumentType ?? '')
      setDocumentNumber(editable.identityDocumentNumber ?? '')
      setFile(null)
      savedProfile = updatedProfile
      return 'Identity proof saved.'
    })
    return savedProfile
  }

  async function viewSavedDocument() {
    actions.setError('')
    try {
      const document = await downloadOwnIdentityDocument(token)
      openBlobInNewTab(document.blob)
    } catch (viewError) {
      actions.setError(toErrorMessage(viewError, 'Unable to open the identity document.'))
    }
  }

  return {
    documentType,
    setDocumentType,
    documentNumber,
    setDocumentNumber,
    file,
    setFile,
    hasChanges,
    needsNewFile,
    save,
    viewSavedDocument,
  }
}

export type IdentityProof = ReturnType<typeof useIdentityProof>
