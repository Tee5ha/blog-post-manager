import { apiBaseUrl } from './config'
import type { AuthResponse } from './types'

type Listener = (session: AuthResponse | null) => void

let current: AuthResponse | null = null
let pendingRefresh: Promise<AuthResponse | null> | null = null
const listeners = new Set<Listener>()

async function requestRefresh(): Promise<AuthResponse | null> {
  try {
    const response = await fetch(`${apiBaseUrl}/v1/auth/refresh`, { method: 'POST', credentials: 'include' })
    if (!response.ok) return null
    return (await response.json()) as AuthResponse
  } catch {
    return null
  }
}

export const session = {
  accessToken(): string | null {
    return current?.accessToken ?? null
  },
  set(next: AuthResponse | null) {
    current = next
    for (const listener of listeners) listener(next)
  },
  updateUser(user: AuthResponse['user']) {
    if (current) session.set({ ...current, user })
  },
  subscribe(listener: Listener): () => void {
    listeners.add(listener)
    return () => listeners.delete(listener)
  },
  refresh(): Promise<AuthResponse | null> {
    pendingRefresh ??= requestRefresh()
      .then((next) => {
        session.set(next)
        return next
      })
      .finally(() => {
        pendingRefresh = null
      })
    return pendingRefresh
  },
}
