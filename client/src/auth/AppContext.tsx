import { createContext, useCallback, useContext, useMemo, useState, type ReactNode } from 'react'
import { tokenStore } from '../api/client'

// App-wide state: who is signed in, which mess is selected, and which month is being viewed.

interface AppState {
  isSignedIn: boolean
  signIn: (token: string) => void
  signOut: () => void
  messId: string | null
  selectMess: (messId: string | null) => void
  year: number
  month: number
  setMonth: (year: number, month: number) => void
}

const AppContext = createContext<AppState | null>(null)
const MESS_KEY = 'messmate.messId'

export function AppProvider({ children }: { children: ReactNode }) {
  const [isSignedIn, setSignedIn] = useState(() => tokenStore.get() !== null)
  const [messId, setMessId] = useState(() => localStorage.getItem(MESS_KEY))
  const [period, setPeriod] = useState(() => {
    const now = new Date()
    return { year: now.getFullYear(), month: now.getMonth() + 1 }
  })

  const signIn = useCallback((token: string) => {
    tokenStore.set(token)
    setSignedIn(true)
  }, [])

  const selectMess = useCallback((id: string | null) => {
    if (id) localStorage.setItem(MESS_KEY, id)
    else localStorage.removeItem(MESS_KEY)
    setMessId(id)
  }, [])

  const signOut = useCallback(() => {
    tokenStore.clear()
    selectMess(null)
    setSignedIn(false)
  }, [selectMess])

  const setMonth = useCallback((year: number, month: number) => setPeriod({ year, month }), [])

  // useMemo/useCallback keep the same object between renders, so effects that depend on
  // these functions (for example in App.tsx) do not run again on every render.
  const value = useMemo<AppState>(
    () => ({ isSignedIn, signIn, signOut, messId, selectMess, year: period.year, month: period.month, setMonth }),
    [isSignedIn, signIn, signOut, messId, selectMess, period, setMonth],
  )

  return <AppContext.Provider value={value}>{children}</AppContext.Provider>
}

export function useApp() {
  const context = useContext(AppContext)
  if (!context) throw new Error('useApp must be used inside <AppProvider>.')
  return context
}
