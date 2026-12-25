import { useState, type FormEvent } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { createCatalogueCategory } from '../api/catalogueApi'
import { useAuth } from '../auth/useAuth'
import { RequiredLabel } from '../components/RequiredLabel'

export function AdminAddCategoryPage() {
  const { token } = useAuth()
  const navigate = useNavigate()
  const [categoryName, setCategoryName] = useState('')
  const [categoryDescription, setCategoryDescription] = useState('')
  const [error, setError] = useState('')
  const [isSaving, setIsSaving] = useState(false)

  if (!token) {
    return null
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (!token) {
      return
    }

    setError('')
    setIsSaving(true)

    try {
      await createCatalogueCategory(token, { name: categoryName, description: categoryDescription })
      navigate('/catalogue', { state: { statusMessage: 'Category added to the catalogue.' } })
    } catch (submitError) {
      setError(submitError instanceof Error ? submitError.message : 'The request could not be completed.')
    } finally {
      setIsSaving(false)
    }
  }

  return (
    <div className="workspace-page">
      <section className="workspace-hero">
        <div>
          <p className="eyebrow">Admin</p>
          <h1>Add category</h1>
          <p>Create a catalogue category that services and providers can use.</p>
        </div>
      </section>

      <section className="workspace-card">
        <Link className="secondary-link" to="/catalogue">
          Back to services
        </Link>
        <form className="stack-form" onSubmit={handleSubmit}>
          <label>
            <RequiredLabel>New category</RequiredLabel>
            <input value={categoryName} onChange={(event) => setCategoryName(event.target.value)} required />
          </label>
          <label>
            Category description
            <input
              value={categoryDescription}
              onChange={(event) => setCategoryDescription(event.target.value)}
            />
          </label>
          <div className="action-row">
            <button type="submit" disabled={isSaving}>
              {isSaving ? 'Adding category...' : 'Add category'}
            </button>
            <button
              type="button"
              className="secondary-button"
              disabled={isSaving}
              onClick={() => navigate('/catalogue')}
            >
              Cancel
            </button>
          </div>
        </form>
        {error ? <p className="form-error" role="alert">{error}</p> : null}
      </section>
    </div>
  )
}
