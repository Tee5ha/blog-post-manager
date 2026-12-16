import { apiBaseUrl } from './config'
import { ApiError, NetworkError, type ProblemDetails } from './errors'
import { session } from './session'

type Method = 'GET' | 'POST' | 'PUT' | 'DELETE'

export interface RequestOptions {
  method?: Method
  body?: unknown
  ifMatch?: string
  signal?: AbortSignal
  retryOnUnauthorized?: boolean
}

export interface ApiResponse<T> {
  data: T
  etag: string | null
}

function buildHeaders(options: RequestOptions): Headers {
  const headers = new Headers({ Accept: 'application/json, application/problem+json' })
  if (options.body !== undefined) headers.set('Content-Type', 'application/json')
  if (options.ifMatch) headers.set('If-Match', options.ifMatch)
  const token = session.accessToken()
  if (token) headers.set('Authorization', `Bearer ${token}`)
  return headers
}

async function readProblem(response: Response): Promise<ProblemDetails> {
  try {
    return (await response.json()) as ProblemDetails
  } catch {
    return { status: response.status, title: response.statusText }
  }
}

export async function request<T>(path: string, options: RequestOptions = {}): Promise<ApiResponse<T>> {
  let response: Response
  try {
    response = await fetch(`${apiBaseUrl}${path}`, {
      method: options.method ?? 'GET',
      headers: buildHeaders(options),
      body: options.body === undefined ? undefined : JSON.stringify(options.body),
      credentials: 'include',
      signal: options.signal,
    })
  } catch (error) {
    if (error instanceof DOMException && error.name === 'AbortError') throw error
    throw new NetworkError()
  }

  if (response.status === 401 && options.retryOnUnauthorized !== false) {
    const refreshed = await session.refresh()
    if (refreshed) return request<T>(path, { ...options, retryOnUnauthorized: false })
  }

  if (!response.ok) throw new ApiError(response.status, await readProblem(response))

  const etag = response.headers.get('ETag')
  if (response.status === 204) return { data: undefined as T, etag }
  return { data: (await response.json()) as T, etag }
}

export function toQueryString(params: Record<string, string | number | undefined>): string {
  const search = new URLSearchParams()
  for (const [key, value] of Object.entries(params)) {
    if (value !== undefined && value !== '') search.set(key, String(value))
  }
  const text = search.toString()
  return text ? `?${text}` : ''
}
