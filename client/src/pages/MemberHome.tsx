import CalendarIcon from '@mui/icons-material/CalendarMonthOutlined'
import HomeIcon from '@mui/icons-material/Home'
import PersonIcon from '@mui/icons-material/AccountCircleOutlined'
import RentIcon from '@mui/icons-material/HomeOutlined'
import SettingsIcon from '@mui/icons-material/SettingsOutlined'
import ShoppingCartIcon from '@mui/icons-material/ShoppingCartOutlined'
import WalletIcon from '@mui/icons-material/AccountBalanceWalletOutlined'
import HomeWorkIcon from '@mui/icons-material/HomeWorkOutlined'
import { Box, Typography } from '@mui/material'
import type { ComponentProps } from 'react'
import { MemberDataProvider, useMember } from '../member/data'
import { MemberBazarPage } from '../member/MemberBazarPage'
import { MemberDashboard } from '../member/MemberDashboard'
import { MemberMealPage } from '../member/MemberMealPage'
import { MemberProfilePage } from '../member/MemberProfilePage'
import { MemberRentPage } from '../member/MemberRentPage'
import { MemberSettingsPage } from '../member/MemberSettingsPage'
import { MyMealsPage } from '../member/MyMealsPage'
import { useMemberNews } from '../member/notifications'
import { AppLayout } from '../shell/AppLayout'
import { fullPageState } from '../shell/fullPageState'
import { useReadState } from '../shell/notifications'
import { NotificationsPage } from '../shell/NotificationsPage'
import { useMess } from '../useMess'

const MENU: ComponentProps<typeof AppLayout>['menu'] = [
  { page: 'dashboard', label: 'Meal Dashboard', icon: <HomeIcon /> },
  { page: 'meal-account', label: 'My Meal Account', icon: <WalletIcon /> },
  { page: 'my-meals', label: 'My Meals', icon: <CalendarIcon /> },
  { page: 'bazar', label: 'My Bazar', icon: <ShoppingCartIcon /> },
  { page: 'rent-bills', label: 'My Rent & Bills', icon: <RentIcon /> },
  { page: 'my-profile', label: 'My Profile', icon: <PersonIcon /> },
  { page: 'mess-settings', label: 'Settings', icon: <SettingsIcon /> },
]

/**
 * A member's side, the shared meal account, and only their own meals,
 * bazar, rent & bills and profile. Co-hosts get extra tabs to enter everyone's meals and approve bazar.
 */
export function MemberHome() {
  return (
    <MemberDataProvider fallback={fullPageState}>
      <Member />
    </MemberDataProvider>
  )
}

function Member() {
  const status = useMember()
  const { mess, isCoHost } = useMess()
  const { data } = status
  const role = isCoHost ? 'Co-host' : 'Member'
  const notifications = useReadState(useMemberNews(), `messmate.read.${mess?.messId}.${data.me.userId}`)
  const myItems = [...new Set(data.bazar.entries.filter((e) => e.buyerMemberId === mess?.myMemberId).flatMap((e) => e.lines.map((l) => l.itemName)))]

  return (
    <AppLayout
      menu={MENU}
      me={data.me}
      role={role}
      status={status}
      notifications={notifications}
      searchable={[
        { label: 'Members Balance', group: 'Pages', page: 'dashboard', tab: 'mess' },
        { label: 'Notifications', group: 'Pages', page: 'notifications' },
        ...myItems.map((name) => ({ label: name, group: 'My bazar this month', page: 'bazar' as const, search: name })),
      ]}
      card={<MyMessCard name={mess?.name ?? ''} />}
      pages={{
        dashboard: <MemberDashboard />,
        'meal-account': <MemberMealPage />,
        'my-meals': <MyMealsPage />,
        'rent-bills': <MemberRentPage />,
        bazar: <MemberBazarPage />,
        notifications: <NotificationsPage />,
        'mess-settings': <MemberSettingsPage />,
        'my-profile': <MemberProfilePage role={role} />,
      }}
    />
  )
}

function MyMessCard({ name }: { name: string }) {
  return (
    <Box sx={{ display: 'flex', alignItems: 'center', gap: 1.75 }}>
      <HomeWorkIcon color="primary" />
      <Box sx={{ minWidth: 0 }}>
        <Typography variant="caption" color="text.secondary" component="div">My Mess</Typography>
        <Typography variant="body2" sx={{ fontWeight: 700 }}>{name}</Typography>
      </Box>
    </Box>
  )
}
