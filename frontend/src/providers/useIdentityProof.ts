import { useState } from 'react'
import {
  downloadOwnIdentityDocument,
  updateOwnProviderIdentity,
  type ProviderProfile,
} from '../api/providerApi'
import { openBlobInNewTab } from '../shared/openBlobInNewTab'
import { toErrorMessage, type ActionRunner } from './useActionRunner'

export function useIdentityProof(
  token: string,
  profile: ProviderProfile | null,
  setProfile: (profile: ProviderProfile) => void,
  actions: ActionRunner,
) {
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

  const hasDraft =
    Boolean(documentType) &&
    Boolean(documentNumber.trim()) &&
    Boolean(file || profile?.identityDocumentFileName)

  function save() {
    return actions.runAction(async () => {
      const savedProfile = await updateOwnProviderIdentity(token, { documentType, documentNumber, file })
      setProfile(savedProfile)
      setDocumentType(savedProfile.identityDocumentType ?? '')
      setDocumentNumber(savedProfile.identityDocumentNumber ?? '')
      setFile(null)
      return 'Identity proof saved. You can add your services next.'
    })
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
    hasDraft,
    save,
    viewSavedDocument,
  }
}

export type IdentityProof = ReturnType<typeof useIdentityProof>
