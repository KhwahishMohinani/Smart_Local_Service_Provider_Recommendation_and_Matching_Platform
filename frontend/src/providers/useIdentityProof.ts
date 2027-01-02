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
  const savedDocumentFileName = profile?.identityDocumentFileName ?? ''
  const [documentType, setDocumentType] = useState(savedDocumentType)
  const [documentNumber, setDocumentNumber] = useState(savedDocumentNumber)
  const [file, setFile] = useState<File | null>(null)
  const [savedFileRemoved, setSavedFileRemoved] = useState(false)
  const [syncedDocument, setSyncedDocument] = useState({
    type: savedDocumentType,
    number: savedDocumentNumber,
    fileName: savedDocumentFileName,
  })

  if (
    syncedDocument.type !== savedDocumentType ||
    syncedDocument.number !== savedDocumentNumber ||
    syncedDocument.fileName !== savedDocumentFileName
  ) {
    setSyncedDocument({
      type: savedDocumentType,
      number: savedDocumentNumber,
      fileName: savedDocumentFileName,
    })
    setDocumentType(savedDocumentType)
    setDocumentNumber(savedDocumentNumber)
    setFile(null)
    setSavedFileRemoved(false)
  }

  const needsNewFile =
    Boolean(savedDocumentType) &&
    documentType !== savedDocumentType &&
    documentType !== liveProfile?.identityDocumentType
  const keepsSavedFile = Boolean(savedDocumentFileName) && !savedFileRemoved && !needsNewFile
  const hasFile = file !== null || keepsSavedFile
  const currentFileName = file?.name ?? (keepsSavedFile ? savedDocumentFileName : null)
  const hasChanges =
    documentType !== savedDocumentType ||
    documentNumber.trim() !== savedDocumentNumber ||
    file !== null ||
    (savedFileRemoved && Boolean(savedDocumentFileName))

  function removeFile() {
    setFile(null)
    if (savedDocumentFileName) {
      setSavedFileRemoved(true)
    }
  }

  async function save(): Promise<ProviderProfile | null> {
    let savedProfile: ProviderProfile | null = null
    await actions.runAction(async () => {
      const updatedProfile = await updateOwnProviderIdentity(token, { documentType, documentNumber, file })
      const editable = toEditableProfile(updatedProfile)
      setProfile(updatedProfile)
      setDocumentType(editable.identityDocumentType ?? '')
      setDocumentNumber(editable.identityDocumentNumber ?? '')
      setFile(null)
      setSavedFileRemoved(false)
      savedProfile = updatedProfile
      return 'Identity proof saved.'
    })
    return savedProfile
  }

  async function viewCurrentDocument() {
    actions.setError('')
    if (file) {
      openBlobInNewTab(file)
      return
    }

    if (!keepsSavedFile) {
      return
    }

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
    hasFile,
    currentFileName,
    hasChanges,
    needsNewFile,
    savedFileRemoved,
    removeFile,
    save,
    viewCurrentDocument,
  }
}

export type IdentityProof = ReturnType<typeof useIdentityProof>
