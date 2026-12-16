import { useQueryClient } from '@tanstack/react-query'
import { useCallback, useEffect, useMemo, useReducer, type ReactNode } from 'react'
import { authApi } from '@/lib/api/endpoints'
import { session } from '@/lib/api/session'
import { AuthContext, authReducer, type AuthContextValue } from './auth-context'

export function AuthProvider({ children }: { children: ReactNode }) {
  const [state, dispatch] = useReducer(authReducer, { status: 'loading', user: null })
  const queryClient = useQueryClient()

  useEffect(() => {
    const unsubscribe = session.subscribe((next) => {
      dispatch(next ? { type: 'signedIn', user: next.user } : { type: 'signedOut' })
    })
    void session.refresh()
    return unsubscribe
  }, [])

  useEffect(() => {
    if (state.status !== 'loading') void queryClient.invalidateQueries({ queryKey: ['posts'] })
  }, [state.user?.id, state.status, queryClient])

  const login = useCallback(async (email: string, password: string) => {
    session.set(await authApi.login(email, password))
  }, [])

  const register = useCallback(async (email: string, password: string, displayName: string) => {
    session.set(await authApi.register(email, password, displayName))
  }, [])

  const logout = useCallback(async () => {
    try {
      await authApi.logout()
    } finally {
      session.set(null)
      queryClient.removeQueries({ queryKey: ['posts', 'mine'] })
      queryClient.removeQueries({ queryKey: ['reading'] })
    }
  }, [queryClient])

  const canManage = useCallback(
    (authorId: string) => state.user !== null && (state.user.role === 'admin' || state.user.id === authorId),
    [state.user],
  )

  const value = useMemo<AuthContextValue>(
    () => ({ ...state, login, register, logout, canManage }),
    [state, login, register, logout, canManage],
  )

  return <AuthContext value={value}>{children}</AuthContext>
}
