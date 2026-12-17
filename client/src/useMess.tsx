import { createContext, useContext, type ReactNode } from 'react'
import { messApi } from './api/endpoints'
import type { MessDetails } from './api/types'
import { useApp } from './auth/AppContext'
import { useLoad } from './useLoad'

interface MessState {
  mess: MessDetails | null
  isManager: boolean
  /** A co-host may enter meals and bazar for everyone, nothing else. */
  isCoHost: boolean
  /** Set when the mess could not be loaded (for example you were removed from it). */
  error: string | null
  reload: () => Promise<void>
}

const MessContext = createContext<MessState | null>(null)

/** Loads the selected mess once and shares it with every section on the page. */
export function MessProvider({ children }: { children: ReactNode }) {
  const { messId } = useApp()
  const { data, error, reload } = useLoad(() => messApi.details(messId!), [messId])
  const value: MessState = {
    mess: data,
    isManager: data?.myRole === 'Manager',
    isCoHost: data?.isCoHost ?? false,
    error,
    reload,
  }
  return <MessContext.Provider value={value}>{children}</MessContext.Provider>
}

/** Details of the selected mess, including whether the signed-in user is its Manager or a co-host. */
export function useMess() {
  const context = useContext(MessContext)
  if (!context) throw new Error('useMess must be used inside <MessProvider>.')
  return context
}
