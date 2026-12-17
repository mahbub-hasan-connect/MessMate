import AccountCircleIcon from '@mui/icons-material/AccountCircle'
import DashboardIcon from '@mui/icons-material/Dashboard'
import EditCalendarIcon from '@mui/icons-material/EditCalendar'
import GavelIcon from '@mui/icons-material/Gavel'
import InsightsIcon from '@mui/icons-material/Insights'
import ReceiptLongIcon from '@mui/icons-material/ReceiptLong'
import RestaurantIcon from '@mui/icons-material/Restaurant'
import ShoppingBasketIcon from '@mui/icons-material/ShoppingBasket'
import ShoppingCartIcon from '@mui/icons-material/ShoppingCart'
import { useMemo } from 'react'
import { ScrollSpyLayout, type PageSection } from '../components/ScrollSpyLayout'
import { MyBazarSection } from '../sections/MyBazarSection'
import { MyBillsSection } from '../sections/MyBillsSection'
import { MyDashboardSection } from '../sections/MyDashboardSection'
import { MyMealsSection } from '../sections/MyMealsSection'
import { MyProfileSection } from '../sections/MyProfileSection'
import { OverviewSection } from '../sections/OverviewSection'
import { RulesSection } from '../sections/RulesSection'
import { useMess } from '../useMess'
import { BazarPage } from './BazarPage'
import { MealsPage } from './MealsPage'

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
      { id: 'my-meals', label: 'My meals', icon: <RestaurantIcon />, content: <MyMealsSection /> },
      { id: 'my-bazar', label: 'My bazar', icon: <ShoppingBasketIcon />, content: <MyBazarSection /> },
      { id: 'my-bills', label: 'My bills', icon: <ReceiptLongIcon />, content: <MyBillsSection /> },
      ...(isCoHost
        ? [
            { id: 'meal-entry', label: 'Meal entry (co-host)', icon: <EditCalendarIcon />, content: <MealsPage /> },
            { id: 'bazar-entry', label: 'Bazar entry (co-host)', icon: <ShoppingCartIcon />, content: <BazarPage /> },
          ]
        : []),
      { id: 'my-profile', label: 'My profile', icon: <AccountCircleIcon />, content: <MyProfileSection /> },
      { id: 'rules', label: 'Mess rules', icon: <GavelIcon />, content: <RulesSection /> },
    ],
    [isCoHost],
  )
  return <ScrollSpyLayout sections={sections} />
}
