import GroupsIcon from '@mui/icons-material/GroupsOutlined'
import HomeIcon from '@mui/icons-material/HomeOutlined'
import NotificationsIcon from '@mui/icons-material/NotificationsOutlined'
import PersonAddIcon from '@mui/icons-material/PersonAddAlt1'
import RestaurantIcon from '@mui/icons-material/Restaurant'
import SettingsIcon from '@mui/icons-material/SettingsOutlined'
import ShoppingCartIcon from '@mui/icons-material/ShoppingCartOutlined'
import WalletIcon from '@mui/icons-material/AccountBalanceWallet'
import { Box, Button, Typography } from '@mui/material'
import type { ComponentProps } from 'react'
import { billLabel } from '../format'
import { DashboardPage } from '../manager/DashboardPage'
import { ManagerDataProvider, useManager } from '../manager/data'
import { ManagerBazarPage } from '../manager/ManagerBazarPage'
import { MealAccountPage } from '../manager/MealAccountPage'
import { MembersPage } from '../manager/MembersPage'
import { useManagerNews } from '../manager/notifications'
import { RentBillsPage } from '../manager/RentBillsPage'
import { SettingsPage } from '../manager/SettingsPage'
import { AppLayout } from '../shell/AppLayout'
import { fullPageState } from '../shell/fullPageState'
import { useNavigation } from '../shell/navigation'
import { useReadState } from '../shell/notifications'
import { NotificationsPage } from '../shell/NotificationsPage'
import { MyProfilePage } from '../shell/ProfilePage'
import { useMess } from '../useMess'

const MENU: ComponentProps<typeof AppLayout>['menu'] = [
  { page: 'dashboard', label: 'Dashboard', icon: <HomeIcon /> },
  { page: 'meal-account', label: 'Meal Account', icon: <RestaurantIcon /> },
  { page: 'rent-bills', label: 'Rent & Bills', icon: <WalletIcon /> },
  { page: 'bazar', label: 'Bazar', icon: <ShoppingCartIcon /> },
  { page: 'members', label: 'Members', icon: <GroupsIcon /> },
  { page: 'notifications', label: 'Notifications', icon: <NotificationsIcon /> },
  { page: 'mess-settings', label: 'Settings', icon: <SettingsIcon /> },
]

/**
 * The manager's side: a sidebar with one page per job. The meal account and the rent & bills account
 * stay separate pages and are never added together.
 */
export function ManagerHome() {
  return (
    <ManagerDataProvider fallback={fullPageState}>
      <Manager />
    </ManagerDataProvider>
  )
}

function Manager() {
  const status = useManager()
  const { mess } = useMess()
  const { data } = status
  const notifications = useReadState(useManagerNews(), `messmate.read.${mess?.messId}.${data.me.userId}`)
  const items = [...new Set(data.bazar.entries.flatMap((e) => e.lines.map((l) => l.itemName)))]
  const bills = [...new Set(data.bills.bills.map((b) => billLabel(b.category, b.customName)))]

  return (
    <AppLayout
      menu={MENU}
      me={data.me}
      role="Manager"
      status={status}
      notifications={notifications}
      searchable={[
        ...data.members.map((m) => ({ label: m.fullName, group: 'Members', page: 'members' as const, search: m.fullName })),
        ...items.map((name) => ({ label: name, group: 'Bazar this month', page: 'bazar' as const, search: name })),
        ...bills.map((name) => ({ label: name, group: 'Bills this month', page: 'rent-bills' as const, search: name })),
      ]}
      card={<NewMemberCard />}
      pages={{
        dashboard: <DashboardPage />,
        'meal-account': <MealAccountPage />,
        'rent-bills': <RentBillsPage />,
        bazar: <ManagerBazarPage />,
        members: <MembersPage />,
        notifications: <NotificationsPage />,
        'mess-settings': <SettingsPage />,
        'my-profile': <MyProfilePage me={data.me} role="Manager" messName={mess?.name ?? ''} note="Your own details. Your change is saved at once." />,
      }}
    />
  )
}

function NewMemberCard() {
  const { go } = useNavigation()
  return (
    <Box sx={{ textAlign: 'center' }}>
      <Typography sx={{ fontWeight: 700 }}>New member?</Typography>
      <Typography variant="caption" color="text.secondary" component="div" sx={{ mb: 1.25 }}>
        Share the mess code so they can join
      </Typography>
      <Button variant="contained" size="small" fullWidth startIcon={<PersonAddIcon />} onClick={() => go('members', 'add')}>
        Add Member
      </Button>
    </Box>
  )
}
