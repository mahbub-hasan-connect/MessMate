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
