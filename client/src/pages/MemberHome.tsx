import AccountCircleIcon from '@mui/icons-material/AccountCircle'
import DashboardIcon from '@mui/icons-material/Dashboard'
import EditCalendarIcon from '@mui/icons-material/EditCalendar'
import PaymentsIcon from '@mui/icons-material/Payments'
import ReceiptLongIcon from '@mui/icons-material/ReceiptLong'
import RestaurantIcon from '@mui/icons-material/Restaurant'
import ShoppingBasketIcon from '@mui/icons-material/ShoppingBasket'
import ShoppingCartIcon from '@mui/icons-material/ShoppingCart'
import { useMemo } from 'react'
import { ScrollSpyLayout, type AccountViews } from '../components/ScrollSpyLayout'
import { MyBazarSection } from '../sections/MyBazarSection'
import { MyBillsSection } from '../sections/MyBillsSection'
import { MyMealAccountSection } from '../sections/MyMealAccountSection'
import { MyMealsSection } from '../sections/MyMealsSection'
import { MyProfileSection } from '../sections/MyProfileSection'
import { OverviewSection } from '../sections/OverviewSection'
import { useMess } from '../useMess'
import { BazarPage } from './BazarPage'
import { MealsPage } from './MealsPage'

/**
 * A member's pages: the meal account (opens on the mess's meal dashboard) and the rent & bills
 * account are separate, switched in the top bar; my profile opens from the avatar menu. Co-hosts
 * get two extra meal-account sections to enter meals and bazar for everyone.
 */
export function MemberHome() {
  const { isCoHost } = useMess()
  const views = useMemo<AccountViews>(
    () => ({
      meal: [
        { id: 'general', label: 'Meal dashboard', icon: <DashboardIcon />, content: <OverviewSection /> },
        { id: 'my-meal-account', label: 'My meal account', icon: <PaymentsIcon />, content: <MyMealAccountSection /> },
        { id: 'my-meals', label: 'My meals', icon: <RestaurantIcon />, content: <MyMealsSection /> },
        { id: 'my-bazar', label: 'My bazar', icon: <ShoppingBasketIcon />, content: <MyBazarSection /> },
        ...(isCoHost
          ? [
              { id: 'meal-entry', label: 'Meal entry', icon: <EditCalendarIcon />, content: <MealsPage />, group: 'Co-host' },
              { id: 'bazar-entry', label: 'Bazar entry', icon: <ShoppingCartIcon />, content: <BazarPage />, group: 'Co-host' },
            ]
          : []),
      ],
      rent: [{ id: 'my-rent', label: 'My rent & bills', icon: <ReceiptLongIcon />, content: <MyBillsSection /> }],
      profile: [{ id: 'my-profile', label: 'My profile', icon: <AccountCircleIcon />, content: <MyProfileSection /> }],
    }),
    [isCoHost],
  )
  return <ScrollSpyLayout views={views} />
}
