import { useCallback, useEffect, useState } from 'react'
import { onApprovalsChanged } from '../approvals'
import { useLoad } from '../useLoad'

export interface Notice {
  /** Counts up, so a new message gets its full time on screen. */
  id: number
  type: 'success' | 'error'
  text: string
}

/** What the pages share: the loaded data, and a way to change something. */
export interface MonthState<T> {
  data: T
  loading: boolean
  /** Runs a change, shows the result in a small message and reloads everything. Returns whether it worked. */
  act: (action: () => Promise<unknown>, success: string) => Promise<boolean>
  notice: Notice | null
  clearNotice: () => void
}

const REFRESH_MS = 30_000

/** Loads a month for all pages together, so switching pages is instant, and keeps it fresh. */
export function useMonthData<T>(loader: () => Promise<T>, deps: unknown[]) {
  const [notice, setNotice] = useState<Notice | null>(null)
  const { data, error, loading, reload } = useLoad(loader, deps)

  useEffect(() => {
    const timer = window.setInterval(() => void reload(), REFRESH_MS)
    const stop = onApprovalsChanged(() => void reload())
    return () => {
      window.clearInterval(timer)
      stop()
    }
  }, [reload])

  const act = useCallback(
    async (action: () => Promise<unknown>, success: string) => {
      try {
        await action()
        setNotice((n) => ({ id: (n?.id ?? 0) + 1, type: 'success', text: success }))
        await reload()
        return true
      } catch (e) {
        const text = e instanceof Error ? e.message : 'Something went wrong.'
        setNotice((n) => ({ id: (n?.id ?? 0) + 1, type: 'error', text }))
        return false
      }
    },
    [reload],
  )
  const clearNotice = useCallback(() => setNotice(null), [])
  return { data, error, loading, act, notice, clearNotice }
}
