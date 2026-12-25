import { createContext, useContext, type ReactNode } from 'react'
import { auditApi, bazarApi, billApi, dashboardApi, messApi, profileApi } from '../api/endpoints'
import type { AuditEntry, BazarMonth, BillMonth, Dashboard, JoinRequest, Member, MemberBillsRow, Profile, ProfileChange } from '../api/types'
import { useApp } from '../auth/AppContext'
import { previousMonth } from '../compare'
import { useMonthData, type MonthState } from '../shell/useMonthData'

/** Everything the manager's pages show for one month, loaded together so switching pages is instant. */
export interface MonthData {
  year: number
  month: number
  meal: Dashboard
  lastMeal: Dashboard
  bills: BillMonth
  lastBills: BillMonth
  billRows: MemberBillsRow[]
  bazar: BazarMonth
  members: Member[]
  changes: ProfileChange[]
  requests: JoinRequest[]
  activity: AuditEntry[]
  me: Profile
}

const ManagerContext = createContext<MonthState<MonthData> | null>(null)

export function ManagerDataProvider({ children, fallback }: { children: ReactNode; fallback: (error: string | null) => ReactNode }) {
  const { messId, year, month } = useApp()
  const { data, error, ...rest } = useMonthData(async (): Promise<MonthData> => {
    const before = previousMonth(year, month)
    const [meal, lastMeal, bills, lastBills, billRows, bazar, members, changes, requests, activity, me] = await Promise.all([
      dashboardApi.get(messId!, year, month),
      dashboardApi.get(messId!, before.year, before.month),
      billApi.month(messId!, year, month),
      billApi.month(messId!, before.year, before.month),
      billApi.members(messId!, year, month),
      bazarApi.month(messId!, year, month),
      messApi.members(messId!),
      profileApi.pendingChanges(messId!),
      messApi.joinRequests(messId!),
      auditApi.recent(messId!),
      profileApi.get(),
    ])
    return { year, month, meal, lastMeal, bills, lastBills, billRows, bazar, members, changes, requests, activity, me }
  }, [messId, year, month])

  if (!data) return fallback(error)
  return <ManagerContext.Provider value={{ data, ...rest }}>{children}</ManagerContext.Provider>
}

export function useManager() {
  const context = useContext(ManagerContext)
  if (!context) throw new Error('useManager must be used inside <ManagerDataProvider>.')
  return context
}
