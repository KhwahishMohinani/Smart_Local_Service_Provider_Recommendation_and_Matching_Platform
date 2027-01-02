import { useRef, type FormEvent } from 'react'
import { Eye, FileText, Trash2, Upload } from 'lucide-react'
import { IDENTITY_DOCUMENT_TYPES } from '../providers/providerSetup'
import type { IdentityProof } from '../providers/useIdentityProof'
import { RequiredLabel } from './RequiredLabel'

interface ProviderIdentityFormProps {
  identity: IdentityProof
  isSaving: boolean
  onSubmit: () => Promise<void>
}

export function ProviderIdentityForm({ identity, isSaving, onSubmit }: ProviderIdentityFormProps) {
  const { documentType, documentNumber, currentFileName } = identity
  const fileInputRef = useRef<HTMLInputElement>(null)

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    await onSubmit()
  }

  function removeCurrentFile() {
    identity.removeFile()
    if (fileInputRef.current) {
      fileInputRef.current.value = ''
    }
  }

  return (
    <form id="provider-identity-form" className="stack-form" onSubmit={handleSubmit}>
      <section className="profile-section">
        <h2>Identity proof</h2>
        <p className="field-hint">
          Admin reviews this document before your listing is approved. Upload one clear scan or photo.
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
        <div className="identity-file-field">
          <RequiredLabel>Document file</RequiredLabel>
          {currentFileName ? (
            <>
              <div className="identity-file-card">
                <span className="identity-file-icon" aria-hidden="true">
                  <FileText size={20} />
                </span>
                <div className="identity-file-meta">
                  <strong>{currentFileName}</strong>
                  <span>{fileKindLabel(currentFileName)}</span>
                </div>
                <div className="identity-file-actions">
                  <button
                    type="button"
                    className="secondary-button"
                    onClick={() => void identity.viewCurrentDocument()}
                    disabled={isSaving}
                  >
                    <Eye size={16} aria-hidden="true" />
                    View
                  </button>
                  <button
                    type="button"
                    className="text-button identity-file-remove"
                    aria-label={`Remove ${currentFileName}`}
                    onClick={removeCurrentFile}
                    disabled={isSaving}
                  >
                    <Trash2 size={16} aria-hidden="true" />
                    Remove
                  </button>
                </div>
              </div>
              <span className="field-hint">Remove this file to upload a different one.</span>
            </>
          ) : (
            <label className="identity-file-drop">
              <input
                ref={fileInputRef}
                className="visually-hidden"
                type="file"
                accept=".jpg,.jpeg,.png,.pdf,image/jpeg,image/png,application/pdf"
                onChange={(event) => identity.setFile(event.target.files?.[0] ?? null)}
                required
              />
              <span className="identity-file-icon" aria-hidden="true">
                <Upload size={20} />
              </span>
              <span className="identity-file-drop-copy">
                <strong>Choose file</strong>
                <span className="field-hint">{documentFileHint(identity)}</span>
              </span>
            </label>
          )}
        </div>
      </section>
    </form>
  )
}

function documentFileHint(identity: IdentityProof): string {
  if (identity.needsNewFile) {
    return 'Upload a scan or photo of the new document type. JPG, PNG, or PDF, up to 5 MB.'
  }

  if (identity.savedFileRemoved) {
    return 'Upload a replacement scan or photo. JPG, PNG, or PDF, up to 5 MB.'
  }

  return 'JPG, PNG, or PDF, up to 5 MB. Only one file can be uploaded.'
}

function fileKindLabel(fileName: string): string {
  const extension = fileName.split('.').pop()?.toLowerCase()
  if (extension === 'pdf') {
    return 'PDF document'
  }

  if (extension === 'png') {
    return 'PNG image'
  }

  if (extension === 'jpg' || extension === 'jpeg') {
    return 'JPEG image'
  }

  return 'Identity document'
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
