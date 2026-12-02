import { createContext, useCallback, useContext, useEffect, useMemo, useState } from 'react'
import type { ReactNode } from 'react'
import { hasRole } from './roles'
import { clearSession, readSession, writeSession } from './session'
import type { Session } from './session'

interface AuthContextValue {
  session: Session | null
  isAuthenticated: boolean
  roles: string[]
  subject: string | null
  signIn: (token: string) => void
  signOut: () => void
  hasRole: (required: string | readonly string[]) => boolean
}

const AuthContext = createContext<AuthContextValue | null>(null)

export function AuthProvider({ children }: { children: ReactNode }) {
  const [session, setSession] = useState<Session | null>(() => readSession())

  // Expire the session locally the moment the token lapses.
  useEffect(() => {
    if (!session) {
      return
    }

    const expiresInMs = session.claims.exp * 1000 - Date.now()

    if (expiresInMs <= 0) {
      clearSession()
      setSession(null)
      return
    }

    const timer = window.setTimeout(() => {
      clearSession()
      setSession(null)
    }, expiresInMs)

    return () => window.clearTimeout(timer)
  }, [session])

  const signIn = useCallback((token: string) => {
    setSession(writeSession(token))
  }, [])

  const signOut = useCallback(() => {
    clearSession()
    setSession(null)
  }, [])

  const value = useMemo<AuthContextValue>(() => {
    const roles = session?.claims.role ?? []

    return {
      session,
      isAuthenticated: session !== null,
      roles,
      subject: session?.claims.sub ?? null,
      signIn,
      signOut,
      hasRole: (required) => hasRole(roles, required),
    }
  }, [session, signIn, signOut])

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}

export function useAuth(): AuthContextValue {
  const value = useContext(AuthContext)

  if (!value) {
    throw new Error('useAuth must be used inside <AuthProvider>.')
  }

  return value
}
