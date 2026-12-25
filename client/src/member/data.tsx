import { createContext, useContext, type ReactNode } from 'react'
import { bazarApi, billApi, dashboardApi, depositApi, mealApi, profileApi } from '../api/endpoints'
import type { BazarMonth, Dashboard, DepositMonth, MealBoard, MyBills, MyDashboard, MyProfile, Profile } from '../api/types'
import { useApp } from '../auth/AppContext'
import { previousMonth } from '../compare'
import { useMonthData, type MonthState } from '../shell/useMonthData'

/** A month as a member may see it: the shared meal account, and only their own rent, bills and profile. */
export interface MemberData {
  year: number
  month: number
  meal: Dashboard
  lastMeal: Dashboard
  mine: MyDashboard
  bills: MyBills
  lastBills: MyBills
  bazar: BazarMonth
  deposits: DepositMonth
  board: MealBoard
  profile: MyProfile
  me: Profile
}

const MemberContext = createContext<MonthState<MemberData> | null>(null)

export function MemberDataProvider({ children, fallback }: { children: ReactNode; fallback: (error: string | null) => ReactNode }) {
  const { messId, year, month } = useApp()
  const { data, error, ...rest } = useMonthData(async (): Promise<MemberData> => {
    const before = previousMonth(year, month)
    const [meal, lastMeal, mine, bills, lastBills, bazar, deposits, board, profile, me] = await Promise.all([
      dashboardApi.get(messId!, year, month),
      dashboardApi.get(messId!, before.year, before.month),
      dashboardApi.mine(messId!, year, month),
      billApi.mine(messId!, year, month),
      billApi.mine(messId!, before.year, before.month),
      bazarApi.month(messId!, year, month),
      depositApi.month(messId!, year, month),
      mealApi.board(messId!, year, month),
      profileApi.mine(messId!),
      profileApi.get(),
    ])
    return { year, month, meal, lastMeal, mine, bills, lastBills, bazar, deposits, board, profile, me }
  }, [messId, year, month])

  if (!data) return fallback(error)
  return <MemberContext.Provider value={{ data, ...rest }}>{children}</MemberContext.Provider>
}

export function useMember() {
  const context = useContext(MemberContext)
  if (!context) throw new Error('useMember must be used inside <MemberDataProvider>.')
  return context
}
