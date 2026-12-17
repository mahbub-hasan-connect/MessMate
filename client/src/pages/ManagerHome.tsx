import AccountCircleIcon from '@mui/icons-material/AccountCircle'
import DashboardIcon from '@mui/icons-material/Dashboard'
import GavelIcon from '@mui/icons-material/Gavel'
import GroupIcon from '@mui/icons-material/Group'
import PaymentsIcon from '@mui/icons-material/Payments'
import PersonIcon from '@mui/icons-material/Person'
import ReceiptLongIcon from '@mui/icons-material/ReceiptLong'
import RestaurantIcon from '@mui/icons-material/Restaurant'
import ShoppingBasketIcon from '@mui/icons-material/ShoppingBasket'
import { useMemo } from 'react'
import { ScrollSpyLayout, type PageSection } from '../components/ScrollSpyLayout'
import { BillsSection } from '../sections/BillsSection'
import { MembersSection } from '../sections/MembersSection'
import { MyDashboardSection } from '../sections/MyDashboardSection'
import { MyProfileSection } from '../sections/MyProfileSection'
import { OverviewSection } from '../sections/OverviewSection'
import { RulesSection } from '../sections/RulesSection'
import { BazarPage } from './BazarPage'
import { DepositsPage } from './DepositsPage'
import { MealsPage } from './MealsPage'

/** The manager's single scrolling page. */
export function ManagerHome() {
  const sections = useMemo<PageSection[]>(
    () => [
      { id: 'dashboard', label: 'Dashboard', icon: <DashboardIcon />, content: <OverviewSection /> },
      { id: 'meals', label: 'Meals', icon: <RestaurantIcon />, content: <MealsPage /> },
      { id: 'bazar', label: 'Bazar', icon: <ShoppingBasketIcon />, content: <BazarPage /> },
      { id: 'deposits', label: 'Deposits', icon: <PaymentsIcon />, content: <DepositsPage /> },
      { id: 'bills', label: 'Bills', icon: <ReceiptLongIcon />, content: <BillsSection /> },
      { id: 'members', label: 'Members', icon: <GroupIcon />, content: <MembersSection /> },
      { id: 'rules', label: 'Mess rules', icon: <GavelIcon />, content: <RulesSection /> },
      { id: 'my-account', label: 'My account', icon: <PersonIcon />, content: <MyDashboardSection /> },
      { id: 'my-profile', label: 'My profile', icon: <AccountCircleIcon />, content: <MyProfileSection /> },
    ],
    [],
  )
  return <ScrollSpyLayout sections={sections} />
}
