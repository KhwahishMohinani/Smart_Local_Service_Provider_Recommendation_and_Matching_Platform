interface ApiErrorPayload {
  message?: string
  errors?: string[]
}

export class ApiError extends Error {
  readonly status: number

  constructor(status: number, message: string) {
    super(message)
    this.status = status
  }
}

export async function readErrorMessage(response: Response): Promise<string> {
  try {
    const payload = (await response.json()) as ApiErrorPayload
    if (payload.errors && payload.errors.length > 0) {
      return payload.errors.join(' ')
    }

    if (payload.message) {
      return payload.message
    }
  } catch {
    // Keep a generic message when the API does not return JSON.
  }

  return 'Unable to complete the request. Please try again.'
}

export async function sendJson<T>(
  path: string,
  options: {
    method?: string
    token?: string | null
    body?: unknown
  } = {},
): Promise<T> {
  const headers: Record<string, string> = {}
  if (options.body !== undefined) {
    headers['Content-Type'] = 'application/json'
  }

  if (options.token) {
    headers.Authorization = `Bearer ${options.token}`
  }

  const response = await fetch(path, {
    method: options.method ?? 'GET',
    headers,
    body: options.body === undefined ? undefined : JSON.stringify(options.body),
  })

  if (!response.ok) {
    throw new ApiError(response.status, await readErrorMessage(response))
  }

  if (response.status === 204) {
    return undefined as T
  }

  return (await response.json()) as T
}

export async function sendFormData<T>(
  path: string,
  options: {
    method?: string
    token?: string | null
    body: FormData
  },
): Promise<T> {
  const headers: Record<string, string> = {}
  if (options.token) {
    headers.Authorization = `Bearer ${options.token}`
  }

  const response = await fetch(path, {
    method: options.method ?? 'POST',
    headers,
    body: options.body,
  })

  if (!response.ok) {
    throw new ApiError(response.status, await readErrorMessage(response))
  }

  return (await response.json()) as T
}

export async function downloadFile(
  path: string,
  token: string,
): Promise<{ blob: Blob; fileName: string }> {
  const response = await fetch(path, {
    headers: { Authorization: `Bearer ${token}` },
  })

  if (!response.ok) {
    throw new ApiError(response.status, await readErrorMessage(response))
  }

  const disposition = response.headers.get('Content-Disposition') ?? ''
  const fileNameMatch = disposition.match(/filename\*?=(?:UTF-8''|")?([^\";]+)/i)
  const fileName = fileNameMatch ? decodeURIComponent(fileNameMatch[1].replace(/"/g, '')) : 'identity-document'

  return { blob: await response.blob(), fileName }
}
