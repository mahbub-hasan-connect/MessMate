import AccountBalanceWalletIcon from '@mui/icons-material/AccountBalanceWallet'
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
import { RentDepositsSection } from '../sections/RentDepositsSection'
import { RulesSection } from '../sections/RulesSection'
import { BazarPage } from './BazarPage'
import { DepositsPage } from './DepositsPage'
import { MealsPage } from './MealsPage'

const MEAL = 'Meal account'
const RENT = 'Rent & bills account'

/** The manager's single scrolling page. The sidebar groups the meal account and the rent & bills account apart. */
export function ManagerHome() {
  const sections = useMemo<PageSection[]>(
    () => [
      { id: 'dashboard', label: 'Dashboard', icon: <DashboardIcon />, content: <OverviewSection /> },
      { id: 'meals', label: 'Meals', icon: <RestaurantIcon />, content: <MealsPage />, group: MEAL },
      { id: 'bazar', label: 'Bazar', icon: <ShoppingBasketIcon />, content: <BazarPage />, group: MEAL },
      { id: 'meal-deposits', label: 'Meal deposits', icon: <PaymentsIcon />, content: <DepositsPage />, group: MEAL },
      { id: 'bills', label: 'Bills', icon: <ReceiptLongIcon />, content: <BillsSection />, group: RENT },
      { id: 'rent-deposits', label: 'Rent & bills deposits', icon: <AccountBalanceWalletIcon />, content: <RentDepositsSection />, group: RENT },
      { id: 'members', label: 'Members', icon: <GroupIcon />, content: <MembersSection />, group: 'Mess' },
      { id: 'rules', label: 'Mess rules', icon: <GavelIcon />, content: <RulesSection />, group: 'Mess' },
      { id: 'my-account', label: 'My account', icon: <PersonIcon />, content: <MyDashboardSection />, group: 'Me' },
      { id: 'my-profile', label: 'My profile', icon: <AccountCircleIcon />, content: <MyProfileSection />, group: 'Me' },
    ],
    [],
  )
  return <ScrollSpyLayout sections={sections} />
}
