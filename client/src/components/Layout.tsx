import DashboardIcon from '@mui/icons-material/Dashboard'
import GroupIcon from '@mui/icons-material/Group'
import PaymentsIcon from '@mui/icons-material/Payments'
import ReceiptLongIcon from '@mui/icons-material/ReceiptLong'
import RestaurantIcon from '@mui/icons-material/Restaurant'
import ShoppingBasketIcon from '@mui/icons-material/ShoppingBasket'
import SwapHorizIcon from '@mui/icons-material/SwapHoriz'
import {
  AppBar, Box, Button, Drawer, List, ListItemButton, ListItemIcon, ListItemText, Toolbar, Typography,
} from '@mui/material'
import { NavLink, Outlet } from 'react-router-dom'
import { profileApi } from '../api/endpoints'
import { useApp } from '../auth/AppContext'
import { useLoad } from '../useLoad'
import { useMess } from '../useMess'
import { MonthPicker } from './MonthPicker'

const DRAWER_WIDTH = 220

const links = [
  { to: '/', label: 'Dashboard', icon: <DashboardIcon /> },
  { to: '/meals', label: 'Meals', icon: <RestaurantIcon /> },
  { to: '/bazar', label: 'Bazar', icon: <ShoppingBasketIcon /> },
  { to: '/deposits', label: 'Deposits', icon: <PaymentsIcon /> },
  { to: '/bills', label: 'My bills', icon: <ReceiptLongIcon /> },
  { to: '/members', label: 'Members', icon: <GroupIcon /> },
]

export function Layout() {
  const { signOut, selectMess } = useApp()
  const { mess } = useMess()
  const { data: profile } = useLoad(() => profileApi.get(), [])

  return (
    <Box sx={{ display: 'flex' }}>
      <AppBar position="fixed" sx={{ zIndex: (theme) => theme.zIndex.drawer + 1 }}>
        <Toolbar sx={{ gap: 2 }}>
          <Typography variant="h6" sx={{ fontWeight: 700 }}>
            MessMate
          </Typography>
          {/* Whose account this is and which mess is open, so nobody mixes up accounts. */}
          <Typography variant="body1" noWrap sx={{ flexGrow: 1, opacity: 0.9 }}>
            {profile?.fullName}
            {mess && ` · ${mess.name} (${mess.myRole})`}
          </Typography>
          <MonthPicker />
          <Button color="inherit" startIcon={<SwapHorizIcon />} onClick={() => selectMess(null)}>
            Switch mess
          </Button>
          <Button color="inherit" onClick={signOut}>
            Sign out
          </Button>
        </Toolbar>
      </AppBar>
      <Drawer
        variant="permanent"
        sx={{ width: DRAWER_WIDTH, flexShrink: 0, '& .MuiDrawer-paper': { width: DRAWER_WIDTH, boxSizing: 'border-box' } }}
      >
        <Toolbar />
        <List>
          {links.map((link) => (
            <ListItemButton
              key={link.to}
              component={NavLink}
              to={link.to}
              end
              sx={{ '&.active': { bgcolor: 'action.selected', fontWeight: 600 } }}
            >
              <ListItemIcon>{link.icon}</ListItemIcon>
              <ListItemText primary={link.label} />
            </ListItemButton>
          ))}
        </List>
      </Drawer>
      <Box component="main" sx={{ flexGrow: 1, p: 3, minWidth: 0 }}>
        <Toolbar />
        <Outlet />
      </Box>
    </Box>
  )
}
