import { createContext, useContext } from 'react'

export type PageId = 'dashboard' | 'meal-account' | 'my-meals' | 'rent-bills' | 'bazar' | 'members' | 'notifications' | 'mess-settings' | 'my-profile'

export const PAGE_IDS: PageId[] = ['dashboard', 'meal-account', 'my-meals', 'rent-bills', 'bazar', 'members', 'notifications', 'mess-settings', 'my-profile']

/** Where the person is: the page, the tab in it and a search word handed over by the top search box. */
export interface Place {
  page: PageId
  tab?: string
  search?: string
}

export const NavigationContext = createContext<{ place: Place; go: (page: PageId, tab?: string, search?: string) => void } | null>(null)

export function useNavigation() {
  const context = useContext(NavigationContext)
  if (!context) throw new Error('useNavigation must be used inside the app layout.')
  return context
}
