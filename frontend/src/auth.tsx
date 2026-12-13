import { createContext, useCallback, useContext, useEffect, useMemo, useState } from 'react'
import type { ReactNode } from 'react'
import { api, tokenStore, type AuthResponse, type User } from './api'

type AuthState = {
  user: User | null
  /** True until the stored token (if any) has been checked with the server. */
  loading: boolean
  login: (email: string, password: string) => Promise<User>
  register: (email: string, password: string, displayName: string) => Promise<User>
  logout: () => void
}

const AuthContext = createContext<AuthState | null>(null)

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<User | null>(null)
  const [loading, setLoading] = useState(() => tokenStore.get() !== null)

  // Restore the session on page load, and drop a token the server no longer accepts.
  useEffect(() => {
    if (!tokenStore.get()) return
    api.me().then(setUser).catch(() => tokenStore.clear()).finally(() => setLoading(false))
  }, [])

  const accept = useCallback((response: AuthResponse) => {
    tokenStore.set(response.token)
    setUser(response.user)
    return response.user
  }, [])

  const value = useMemo<AuthState>(() => ({
    user,
    loading,
    login: async (email, password) => accept(await api.login(email, password)),
    register: async (email, password, displayName) => accept(await api.register(email, password, displayName)),
    logout: () => { tokenStore.clear(); setUser(null) },
  }), [user, loading, accept])

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}

export function useAuth() {
  const context = useContext(AuthContext)
  if (!context) throw new Error('useAuth must be used inside <AuthProvider>')
  return context
}
