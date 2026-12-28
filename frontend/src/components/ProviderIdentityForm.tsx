import { useRef, type FormEvent } from 'react'
import { IDENTITY_DOCUMENT_TYPES } from '../providers/providerSetup'
import type { IdentityProof } from '../providers/useIdentityProof'
import { RequiredLabel } from './RequiredLabel'

interface ProviderIdentityFormProps {
  identity: IdentityProof
  savedFileName: string | null
  isSaving: boolean
  onSubmit: () => Promise<void>
}

export function ProviderIdentityForm({ identity, savedFileName, isSaving, onSubmit }: ProviderIdentityFormProps) {
  const { documentType, documentNumber } = identity
  const selectedFileName = identity.file?.name ?? ''
  const fileInputRef = useRef<HTMLInputElement>(null)

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    await onSubmit()
  }

  function removeSelectedFile() {
    identity.setFile(null)
    if (fileInputRef.current) {
      fileInputRef.current.value = ''
      fileInputRef.current.focus()
    }
  }

  return (
    <form id="provider-identity-form" className="stack-form" onSubmit={handleSubmit}>
      <section className="profile-section">
        <h2>Identity proof</h2>
        <p className="field-hint">
          Admin reviews this document before your listing is approved. Upload a clear scan or photo.
        </p>
        <label>
          <RequiredLabel>Document type</RequiredLabel>
          <select
            value={documentType}
            onChange={(event) => identity.setDocumentType(event.target.value)}
            required
          >
            <option value="">Select a document</option>
            {IDENTITY_DOCUMENT_TYPES.map((document) => (
              <option key={document.value} value={document.value}>
                {document.label}
              </option>
            ))}
          </select>
        </label>
        <label>
          <RequiredLabel>Document number</RequiredLabel>
          <input
            value={documentNumber}
            onChange={(event) => identity.setDocumentNumber(event.target.value)}
            placeholder={documentNumberPlaceholder(documentType)}
            required
          />
        </label>
        <label>
          <RequiredLabel>Document file</RequiredLabel>
          <input
            ref={fileInputRef}
            type="file"
            accept=".jpg,.jpeg,.png,.pdf,image/jpeg,image/png,application/pdf"
            onChange={(event) => identity.setFile(event.target.files?.[0] ?? null)}
            required={(!savedFileName || identity.needsNewFile) && !identity.file}
          />
          <span className="field-hint">
            {identity.needsNewFile
              ? 'Upload a scan or photo of the new document type. JPG, PNG, or PDF, up to 5 MB.'
              : 'JPG, PNG, or PDF, up to 5 MB.'}
          </span>
        </label>
        {selectedFileName ? (
          <p className="field-hint">
            Selected file: {selectedFileName}{' '}
            <button
              type="button"
              className="text-button"
              aria-label={`Remove selected file ${selectedFileName}`}
              onClick={removeSelectedFile}
              disabled={isSaving}
            >
              Remove
            </button>
          </p>
        ) : null}
        {savedFileName ? (
          <p className="field-hint">
            Saved document: {savedFileName}{' '}
            <button
              type="button"
              className="text-button"
              onClick={() => void identity.viewSavedDocument()}
              disabled={isSaving}
            >
              View
            </button>
          </p>
        ) : null}
      </section>
    </form>
  )
}

function documentNumberPlaceholder(documentType: string): string {
  if (documentType === 'Passport') {
    return 'e.g. A1234567'
  }

  if (documentType === 'DrivingLicence') {
    return 'e.g. RJ14 20110012345'
  }

  return 'e.g. 1234 5678 9012'
}
