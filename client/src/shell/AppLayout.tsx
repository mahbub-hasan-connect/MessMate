import AccountCircleIcon from '@mui/icons-material/AccountCircleOutlined'
import DarkModeIcon from '@mui/icons-material/DarkMode'
import ExpandMoreIcon from '@mui/icons-material/ExpandMore'
import LightModeIcon from '@mui/icons-material/LightMode'
import LogoutIcon from '@mui/icons-material/Logout'
import MenuIcon from '@mui/icons-material/Menu'
import NotificationsIcon from '@mui/icons-material/NotificationsOutlined'
import SearchIcon from '@mui/icons-material/Search'
import SettingsIcon from '@mui/icons-material/SettingsOutlined'
import {
  Alert, Autocomplete, Badge, Box, ButtonBase, Drawer, IconButton, InputAdornment, LinearProgress,
  ListItemIcon, Menu, MenuItem, Snackbar, Stack, Switch, TextField, Typography,
} from '@mui/material'
import { createContext, useCallback, useContext, useEffect, useMemo, useState, type ReactNode } from 'react'
import { useApp } from '../auth/AppContext'
import type { Profile } from '../api/types'
import { NavigationContext, PAGE_IDS, useNavigation, type PageId, type Place } from './navigation'
import { NotificationsContext, useNotifications, type Notifications } from './notifications'
import type { MonthState } from './useMonthData'
import { Sidebar } from './Sidebar'
import { useThemeMode } from './themeMode'
import { Backdrop, MemberAvatar } from './ui'

const SIDEBAR = 250

export interface SearchTarget {
  label: string
  /** Heading it is listed under, e.g. "Bazar this month". */
  group: string
  page: PageId
  tab?: string
  search?: string
}

interface LayoutProps {
  menu: { page: PageId; label: string; icon: ReactNode }[]
  pages: Partial<Record<PageId, ReactNode>>
  me: Profile
  role: string
  /** What the top search box finds besides the pages. */
  searchable: SearchTarget[]
  /** The small card in the sidebar. */
  card: ReactNode
  notifications: Notifications
  status: Pick<MonthState<unknown>, 'loading' | 'notice' | 'clearNotice'>
}

const LayoutContext = createContext<LayoutProps | null>(null)

function useLayout() {
  const context = useContext(LayoutContext)
  if (!context) throw new Error('useLayout must be used inside <AppLayout>.')
  return context
}

const pageFromHash = (): PageId => {
  const id = window.location.hash.slice(1) as PageId
  return PAGE_IDS.includes(id) ? id : 'dashboard'
}

/**
 * Sidebar on the left, search / light-dark / bell / account on top, one page at a time.
 * The open page is kept in the address (#bazar), so refresh and the Back button work.
 */
export function AppLayout(props: LayoutProps) {
  const { pages, status, notifications, menu, card } = props
  const sidebar = <Sidebar menu={menu} card={card} />
  const [place, setPlace] = useState<Place & { visit: number }>(() => ({ page: pageFromHash(), visit: 0 }))
  const [menuOpen, setMenuOpen] = useState(false)
  const { loading, notice, clearNotice } = status

  const go = useCallback((page: PageId, tab?: string, search?: string) => {
    setMenuOpen(false)
    if (pageFromHash() !== page) window.history.pushState(null, '', `#${page}`)
    // A new visit number starts the page fresh, with the asked tab and search word.
    setPlace((p) => ({ page, tab, search, visit: p.visit + 1 }))
    window.scrollTo({ top: 0 })
  }, [])

  useEffect(() => {
    const onBack = () => setPlace((p) => ({ page: pageFromHash(), visit: p.visit + 1 }))
    window.addEventListener('popstate', onBack)
    return () => window.removeEventListener('popstate', onBack)
  }, [])

  const navigation = useMemo(() => ({ place, go }), [place, go])
  const paper = { width: SIDEBAR, boxSizing: 'border-box', bgcolor: 'background.default', borderRight: 1, borderColor: 'divider', overflowX: 'hidden' } as const

  return (
    <LayoutContext.Provider value={props}>
    <NavigationContext.Provider value={navigation}>
      <NotificationsContext.Provider value={notifications}>
      <Box sx={{ display: 'flex', minHeight: '100vh' }}>
        <Drawer variant="permanent" sx={{ display: { xs: 'none', md: 'block' }, width: SIDEBAR, flexShrink: 0, '& .MuiDrawer-paper': paper }}>
          {sidebar}
        </Drawer>
        <Drawer open={menuOpen} onClose={() => setMenuOpen(false)} sx={{ display: { md: 'none' }, '& .MuiDrawer-paper': paper }}>
          {sidebar}
        </Drawer>
        <Box sx={{ flexGrow: 1, minWidth: 0, position: 'relative' }}>
          <Backdrop />
          <TopBar onMenu={() => setMenuOpen(true)} />
          <Box sx={{ height: 3 }}>{loading && <LinearProgress sx={{ height: 3 }} />}</Box>
          <Box
            component="main"
            key={place.visit}
            sx={{
              position: 'relative',
              p: { xs: 2, md: 3 },
              maxWidth: 1440,
              mx: 'auto',
              '@keyframes arrive': { from: { opacity: 0, transform: 'translateY(8px)' }, to: { opacity: 1, transform: 'none' } },
              animation: 'arrive .25s ease-out',
              '@media (prefers-reduced-motion: reduce)': { animation: 'none' },
            }}
          >
            {pages[place.page] ?? pages.dashboard}
          </Box>
        </Box>
      </Box>
      <Snackbar key={notice?.id} open={notice !== null} autoHideDuration={5000} onClose={(_, reason) => reason !== 'clickaway' && clearNotice()} anchorOrigin={{ vertical: 'bottom', horizontal: 'center' }}>
        <Alert severity={notice?.type ?? 'success'} variant="filled" onClose={clearNotice}>
          {notice?.text}
        </Alert>
      </Snackbar>
      </NotificationsContext.Provider>
    </NavigationContext.Provider>
    </LayoutContext.Provider>
  )
}

function TopBar({ onMenu }: { onMenu: () => void }) {
  const { go } = useNavigation()
  const { me, role } = useLayout()
  const { signOut } = useApp()
  const { unread } = useNotifications()
  const { mode, setMode } = useThemeMode()
  const [anchor, setAnchor] = useState<HTMLElement | null>(null)

  return (
    <Box
      component="header"
      sx={{ position: 'sticky', top: 0, zIndex: 'appBar', display: 'flex', alignItems: 'center', gap: { xs: 0.5, sm: 1.5 }, px: { xs: 1.5, md: 3 }, py: 1.25, bgcolor: 'background.default', }}
    >
      <IconButton onClick={onMenu} aria-label="Open menu" sx={{ display: { md: 'none' } }}>
        <MenuIcon />
      </IconButton>
      <SearchBox />
      <Box sx={{ flexGrow: 1 }} />
      <Stack direction="row" sx={{ alignItems: 'center', flexShrink: 0 }}>
        {mode === 'light' ? <LightModeIcon fontSize="small" sx={{ color: '#e09a2b', display: { xs: 'none', sm: 'block' } }} /> : <DarkModeIcon fontSize="small" color="primary" sx={{ display: { xs: 'none', sm: 'block' } }} />}
        <Typography variant="body2" color="text.secondary" sx={{ ml: 0.5, display: { xs: 'none', lg: 'block' } }}>
          {mode === 'light' ? 'Light' : 'Dark'}
        </Typography>
        <Switch checked={mode === 'dark'} onChange={(e) => setMode(e.target.checked ? 'dark' : 'light')} slotProps={{ input: { 'aria-label': 'Dark mode' } }} />
      </Stack>
      <IconButton onClick={() => go('notifications')} aria-label={`Notifications: ${unread} unread`}>
        <Badge badgeContent={unread} color="error">
          <NotificationsIcon />
        </Badge>
      </IconButton>
      <ButtonBase onClick={(e) => setAnchor(e.currentTarget)} aria-haspopup="menu" aria-label="Account menu" sx={{ gap: 1.25, borderRadius: '10px', p: 0.5, textAlign: 'left' }}>
        <MemberAvatar id={me.userId} name={me.fullName} size={40} color="primary.main" />
        <Box sx={{ display: { xs: 'none', lg: 'block' } }}>
          <Typography variant="body2" noWrap sx={{ fontWeight: 700, maxWidth: 160 }}>
            {me.fullName}
          </Typography>
          <Typography variant="caption" color="text.secondary" component="div" sx={{ lineHeight: 1.2 }}>
            {role}
          </Typography>
        </Box>
        <ExpandMoreIcon fontSize="small" sx={{ display: { xs: 'none', sm: 'block' } }} />
      </ButtonBase>
      <Menu anchorEl={anchor} open={anchor !== null} onClose={() => setAnchor(null)}>
        <MenuItem onClick={() => { setAnchor(null); go('my-profile') }}>
          <ListItemIcon>
            <AccountCircleIcon fontSize="small" />
          </ListItemIcon>
          My profile
        </MenuItem>
        <MenuItem onClick={() => { setAnchor(null); go('mess-settings') }}>
          <ListItemIcon>
            <SettingsIcon fontSize="small" />
          </ListItemIcon>
          Settings
        </MenuItem>
        <MenuItem onClick={signOut}>
          <ListItemIcon>
            <LogoutIcon fontSize="small" />
          </ListItemIcon>
          Log Out
        </MenuItem>
      </Menu>
    </Box>
  )
}

/** Finds pages and whatever the layout was given to search, and opens the right page. */
function SearchBox() {
  const { go } = useNavigation()
  const { menu, searchable } = useLayout()
  const [text, setText] = useState('')

  const options: SearchTarget[] = [...menu.map((m) => ({ label: m.label, group: 'Pages', page: m.page })), ...searchable]

  return (
    <Autocomplete
      options={options}
      groupBy={(o) => o.group}
      getOptionLabel={(o) => o.label}
      getOptionKey={(o) => `${o.group}-${o.label}-${o.search ?? ''}`}
      value={null}
      inputValue={text}
      onInputChange={(_, value, reason) => setText(reason === 'input' ? value : '')}
      onChange={(_, option) => option && go(option.page, option.tab, option.search)}
      blurOnSelect
      autoHighlight
      noOptionsText="Nothing found"
      forcePopupIcon={false}
      sx={{ flex: { xs: '1 1 80px', sm: '0 1 380px' }, minWidth: 0 }}
      renderInput={(params) => (
        <TextField
          {...params}
          size="small"
          placeholder="Search anything..."
          slotProps={{
            ...params.slotProps,
            htmlInput: { ...params.slotProps.htmlInput, 'aria-label': 'Search anything' },
            input: {
              ...params.slotProps.input,
              startAdornment: (
                <InputAdornment position="start" sx={{ pl: 0.75 }}>
                  <SearchIcon fontSize="small" />
                </InputAdornment>
              ),
            },
          }}
          sx={{ '& .MuiOutlinedInput-root': { borderRadius: 99, bgcolor: 'action.hover' }, '& fieldset': { borderColor: 'transparent' } }}
        />
      )}
    />
  )
}
