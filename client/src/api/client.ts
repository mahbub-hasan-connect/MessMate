// Small wrapper around fetch: adds the JWT, sends/reads JSON, and turns the API's
// ProblemDetails error bodies into a readable Error message.

const TOKEN_KEY = 'messmate.token'

export const tokenStore = {
  get: () => localStorage.getItem(TOKEN_KEY),
  set: (token: string) => localStorage.setItem(TOKEN_KEY, token),
  clear: () => localStorage.removeItem(TOKEN_KEY),
}

export class ApiError extends Error {
  readonly status: number

  constructor(status: number, message: string) {
    super(message)
    this.status = status
  }
}

export async function api<T>(path: string, options: { method?: string; body?: unknown } = {}): Promise<T> {
  const headers: Record<string, string> = {}
  const token = tokenStore.get()
  if (token) headers.Authorization = `Bearer ${token}`
  if (options.body !== undefined) headers['Content-Type'] = 'application/json'

  const response = await fetch(`/api${path}`, {
    method: options.method ?? 'GET',
    headers,
    body: options.body === undefined ? undefined : JSON.stringify(options.body),
  })

  if (response.status === 401) {
    tokenStore.clear()
  }

  if (!response.ok) {
    throw new ApiError(response.status, await readError(response))
  }

  return response.status === 204 ? (undefined as T) : ((await response.json()) as T)
}

/** Sends one file as a multipart form (field "file"); returns the JSON reply, or undefined for 204. */
export async function apiUpload<T>(path: string, file: File, method = 'PUT'): Promise<T> {
  const headers: Record<string, string> = {}
  const token = tokenStore.get()
  if (token) headers.Authorization = `Bearer ${token}`
  const form = new FormData()
  form.append('file', file)

  const response = await fetch(`/api${path}`, { method, headers, body: form })
  if (response.status === 401) tokenStore.clear()
  if (response.status === 413) throw new ApiError(413, 'The file is too big. The limit is 5 MB.')
  if (!response.ok) throw new ApiError(response.status, await readError(response))
  return response.status === 204 ? (undefined as T) : ((await response.json()) as T)
}

/** Downloads a private file (with the JWT) as a Blob; null when it does not exist (404). */
export async function apiBlob(path: string): Promise<Blob | null> {
  const headers: Record<string, string> = {}
  const token = tokenStore.get()
  if (token) headers.Authorization = `Bearer ${token}`

  const response = await fetch(`/api${path}`, { headers })
  if (response.status === 404) return null
  if (response.status === 401) tokenStore.clear()
  if (!response.ok) throw new ApiError(response.status, await readError(response))
  return response.blob()
}

async function readError(response: Response): Promise<string> {
  try {
    const body = await response.json()
    if (body.errors) {
      // Validation errors: { errors: { Field: ["message", ...] } }
      return Object.values(body.errors as Record<string, string[]>).flat().join(' ')
    }
    return body.detail ?? body.message ?? body.title ?? `Request failed (${response.status}).`
  } catch {
    return `Request failed (${response.status}).`
  }
}
