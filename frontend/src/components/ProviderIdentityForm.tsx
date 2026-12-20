import type { FormEvent } from 'react'
import { IDENTITY_DOCUMENT_TYPES } from '../providers/providerSetup'
import { RequiredLabel } from './RequiredLabel'

interface ProviderIdentityFormProps {
  documentType: string
  documentNumber: string
  selectedFileName: string
  savedFileName: string | null
  isSaving: boolean
  onDocumentTypeChange: (documentType: string) => void
  onDocumentNumberChange: (documentNumber: string) => void
  onFileChange: (file: File | null) => void
  onViewSavedDocument: () => Promise<void>
  onSubmit: () => Promise<void>
}

export function ProviderIdentityForm({
  documentType,
  documentNumber,
  selectedFileName,
  savedFileName,
  isSaving,
  onDocumentTypeChange,
  onDocumentNumberChange,
  onFileChange,
  onViewSavedDocument,
  onSubmit,
}: ProviderIdentityFormProps) {
  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    await onSubmit()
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
            onChange={(event) => onDocumentTypeChange(event.target.value)}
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
            onChange={(event) => onDocumentNumberChange(event.target.value)}
            placeholder={documentNumberPlaceholder(documentType)}
            required
          />
        </label>
        <label>
          <RequiredLabel>Document file</RequiredLabel>
          <input
            type="file"
            accept=".jpg,.jpeg,.png,.pdf,image/jpeg,image/png,application/pdf"
            onChange={(event) => onFileChange(event.target.files?.[0] ?? null)}
            required={!savedFileName}
          />
          <span className="field-hint">JPG, PNG, or PDF, up to 5 MB.</span>
        </label>
        {selectedFileName ? <p className="field-hint">Selected file: {selectedFileName}</p> : null}
        {savedFileName ? (
          <p className="field-hint">
            Saved document: {savedFileName}{' '}
            <button
              type="button"
              className="text-button"
              onClick={() => void onViewSavedDocument()}
              disabled={isSaving}
            >
              View
            </button>
          </p>
        ) : null}
      </section>
      <button type="submit" className="visually-hidden" tabIndex={-1} aria-hidden="true" disabled={isSaving}>
        Save
      </button>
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
