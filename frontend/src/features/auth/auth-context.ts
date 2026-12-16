import { createContext, useContext } from 'react'
import type { User } from '@/lib/api/types'

export type AuthStatus = 'loading' | 'authenticated' | 'anonymous'

export interface AuthState {
  status: AuthStatus
  user: User | null
}

export type AuthAction = { type: 'signedIn'; user: User } | { type: 'signedOut' }

export function authReducer(state: AuthState, action: AuthAction): AuthState {
  switch (action.type) {
    case 'signedIn':
      return state.user?.id === action.user.id && state.status === 'authenticated'
        ? state
        : { status: 'authenticated', user: action.user }
    case 'signedOut':
      return state.status === 'anonymous' ? state : { status: 'anonymous', user: null }
  }
}

export interface AuthContextValue extends AuthState {
  login: (email: string, password: string) => Promise<void>
  register: (email: string, password: string, displayName: string) => Promise<void>
  logout: () => Promise<void>
  canManage: (authorId: string) => boolean
}

export const AuthContext = createContext<AuthContextValue | null>(null)

export function useAuth(): AuthContextValue {
  const value = useContext(AuthContext)
  if (!value) throw new Error('useAuth must be used inside AuthProvider.')
  return value
}
