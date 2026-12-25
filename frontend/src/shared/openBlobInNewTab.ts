// The new tab loads the URL asynchronously, so revoking it immediately would leave the tab blank.
const OBJECT_URL_LIFETIME_MS = 60_000

export function openBlobInNewTab(blob: Blob) {
  const url = URL.createObjectURL(blob)
  const link = window.document.createElement('a')
  link.href = url
  link.target = '_blank'
  link.rel = 'noopener noreferrer'
  link.click()
  window.setTimeout(() => URL.revokeObjectURL(url), OBJECT_URL_LIFETIME_MS)
}
