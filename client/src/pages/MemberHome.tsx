import AccountCircleIcon from '@mui/icons-material/AccountCircle'
import DashboardIcon from '@mui/icons-material/Dashboard'
import EditCalendarIcon from '@mui/icons-material/EditCalendar'
import InsightsIcon from '@mui/icons-material/Insights'
import PaymentsIcon from '@mui/icons-material/Payments'
import ReceiptLongIcon from '@mui/icons-material/ReceiptLong'
import RestaurantIcon from '@mui/icons-material/Restaurant'
import ShoppingBasketIcon from '@mui/icons-material/ShoppingBasket'
import ShoppingCartIcon from '@mui/icons-material/ShoppingCart'
import { useMemo } from 'react'
import { ScrollSpyLayout, type PageSection } from '../components/ScrollSpyLayout'
import { MyBazarSection } from '../sections/MyBazarSection'
import { MyBillsSection } from '../sections/MyBillsSection'
import { MyDashboardSection } from '../sections/MyDashboardSection'
import { MyMealAccountSection } from '../sections/MyMealAccountSection'
import { MyMealsSection } from '../sections/MyMealsSection'
import { MyProfileSection } from '../sections/MyProfileSection'
import { OverviewSection } from '../sections/OverviewSection'
import { useMess } from '../useMess'
import { BazarPage } from './BazarPage'
import { MealsPage } from './MealsPage'

const MEAL = 'My meal account'

/**
 * A member's single scrolling page. It opens on the general dashboard (the shared meal
 * account). Co-hosts get two extra sections to enter meals and bazar for everyone.
 */
export function MemberHome() {
  const { isCoHost } = useMess()
  const sections = useMemo<PageSection[]>(
    () => [
      { id: 'general', label: 'General dashboard', icon: <DashboardIcon />, content: <OverviewSection /> },
      { id: 'my-dashboard', label: 'My dashboard', icon: <InsightsIcon />, content: <MyDashboardSection /> },
      { id: 'my-meals', label: 'My meals', icon: <RestaurantIcon />, content: <MyMealsSection />, group: MEAL },
      { id: 'my-bazar', label: 'My bazar', icon: <ShoppingBasketIcon />, content: <MyBazarSection />, group: MEAL },
      { id: 'my-meal-deposits', label: 'My meal deposits', icon: <PaymentsIcon />, content: <MyMealAccountSection />, group: MEAL },
      { id: 'my-bills', label: 'My rent & bills', icon: <ReceiptLongIcon />, content: <MyBillsSection />, group: 'My rent & bills account' },
      ...(isCoHost
        ? [
            { id: 'meal-entry', label: 'Meal entry', icon: <EditCalendarIcon />, content: <MealsPage />, group: 'Co-host' },
            { id: 'bazar-entry', label: 'Bazar entry', icon: <ShoppingCartIcon />, content: <BazarPage />, group: 'Co-host' },
          ]
        : []),
      { id: 'my-profile', label: 'My profile', icon: <AccountCircleIcon />, content: <MyProfileSection />, group: 'Me' },
    ],
    [isCoHost],
  )
  return <ScrollSpyLayout sections={sections} />
}
