import AccountBalanceWalletIcon from '@mui/icons-material/AccountBalanceWallet'
import AccountCircleIcon from '@mui/icons-material/AccountCircle'
import DashboardIcon from '@mui/icons-material/Dashboard'
import GroupIcon from '@mui/icons-material/Group'
import PaymentsIcon from '@mui/icons-material/Payments'
import PersonIcon from '@mui/icons-material/Person'
import ReceiptLongIcon from '@mui/icons-material/ReceiptLong'
import RestaurantIcon from '@mui/icons-material/Restaurant'
import ShoppingBasketIcon from '@mui/icons-material/ShoppingBasket'
import { Box, Stack, Typography } from '@mui/material'
import { useMemo } from 'react'
import { ScrollSpyLayout, type AccountViews } from '../components/ScrollSpyLayout'
import { BillsSection } from '../sections/BillsSection'
import { MembersSection } from '../sections/MembersSection'
import { MyBillsSection } from '../sections/MyBillsSection'
import { MyMealAccountSection } from '../sections/MyMealAccountSection'
import { MyProfileSection } from '../sections/MyProfileSection'
import { OverviewSection } from '../sections/OverviewSection'
import { RentDepositsSection } from '../sections/RentDepositsSection'
import { RulesSection } from '../sections/RulesSection'
import { BazarPage } from './BazarPage'
import { DepositsPage } from './DepositsPage'
import { MealsPage } from './MealsPage'

/**
 * The manager's pages: the meal account and the rent & bills account are separate (switched in the
 * top bar), and so is Members (each member's registration details and the terms new members agree to).
 * My profile opens from the avatar menu.
 */
export function ManagerHome() {
  const views = useMemo<AccountViews>(
    () => ({
      meal: [
        { id: 'dashboard', label: 'Meal dashboard', icon: <DashboardIcon />, content: <OverviewSection /> },
        { id: 'meals', label: 'Meals', icon: <RestaurantIcon />, content: <MealsPage /> },
        { id: 'bazar', label: 'Bazar', icon: <ShoppingBasketIcon />, content: <BazarPage /> },
        { id: 'meal-deposits', label: 'Meal deposits', icon: <PaymentsIcon />, content: <DepositsPage /> },
        { id: 'my-meal-account', label: 'My meal account', icon: <PersonIcon />, content: <MyMealAccountSection /> },
      ],
      rent: [
        { id: 'bills', label: 'Bills', icon: <ReceiptLongIcon />, content: <BillsSection /> },
        { id: 'rent-deposits', label: 'Rent & bills deposits', icon: <AccountBalanceWalletIcon />, content: <RentDepositsSection /> },
        { id: 'my-rent', label: 'My rent & bills', icon: <PersonIcon />, content: <MyBillsSection /> },
      ],
      members: [
        {
          id: 'members',
          label: 'Members',
          icon: <GroupIcon />,
          content: (
            <Stack spacing={4}>
              <MembersSection />
              <Box>
                <Typography variant="h6" sx={{ fontWeight: 700, mb: 1 }}>
                  Terms new members agree to
                </Typography>
                <RulesSection />
              </Box>
            </Stack>
          ),
        },
      ],
      profile: [
        { id: 'my-profile', label: 'My profile', icon: <AccountCircleIcon />, content: <MyProfileSection /> },
      ],
    }),
    [],
  )
  return <ScrollSpyLayout views={views} />
}
