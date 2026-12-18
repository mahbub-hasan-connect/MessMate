import AccountCircleIcon from '@mui/icons-material/AccountCircle'
import GroupIcon from '@mui/icons-material/Group'
import HomeWorkOutlinedIcon from '@mui/icons-material/HomeWorkOutlined'
import LogoutIcon from '@mui/icons-material/Logout'
import ReceiptLongIcon from '@mui/icons-material/ReceiptLong'
import RestaurantIcon from '@mui/icons-material/Restaurant'
import {
  AppBar, Avatar, Box, Button, ButtonBase, Divider, Drawer, List, ListItemButton, ListItemIcon, ListItemText, ListSubheader,
  Menu, MenuItem, Toolbar, Typography,
} from '@mui/material'
import { Fragment, useEffect, useState, type ReactNode } from 'react'
import { profileApi } from '../api/endpoints'
import { useApp } from '../auth/AppContext'
import { useLoad } from '../useLoad'
import { useMess } from '../useMess'
import { MonthPicker } from './MonthPicker'
import { NotificationBell, type NotificationTarget } from './NotificationBell'

const DRAWER_WIDTH = 230
/** A section counts as "current" once its top passes this share of the screen height. */
const SPY_LINE = 0.35

/** First word of a name, for the top bar (the full name is in the tooltip and on My profile). */
const firstName = (fullName: string) => fullName.trim().split(/\s+/)[0] ?? fullName

/** Avatar colour per role, so the role is clear at a glance. */
const ROLE_COLORS = { Manager: '#f59e0b', 'Co-host': '#8b5cf6', Member: '#10b981' } as const

/** "Md. Mahbub Hasan" → "MH": first letters of the first and last name. */
function initials(name: string) {
  const parts = name.trim().split(/\s+/).filter((p) => /[A-Za-z0-9]/.test(p.replace(/\./g, '')) && !p.endsWith('.'))
  const words = parts.length > 0 ? parts : name.trim().split(/\s+/)
  const first = words[0]?.[0] ?? '?'
  const last = words.length > 1 ? words[words.length - 1][0] : ''
  return (first + last).toUpperCase()
}

export interface PageSection {
  id: string
  label: string
  icon: ReactNode
  content: ReactNode
  /** Sidebar heading this section is listed under, e.g. "Meal account". Sections of one group sit together. */
  group?: string
}

/** The separate pages: the meal account, the rent & bills account, members (manager only) and my profile. */
export type AccountView = 'meal' | 'rent' | 'members' | 'profile'

/** The sections of each page. A page without sections (members, for everyone but the manager) has no top-bar button. */
export type AccountViews = Record<'meal' | 'rent' | 'profile', PageSection[]> & { members?: PageSection[] }

const VIEW_KEY = 'messmate.view'

const VIEW_TITLES: Record<AccountView, string> = {
  meal: 'Meal account',
  rent: 'Rent & bills account',
  members: 'Members',
  profile: 'Profile',
}

const savedView = (views: AccountViews): AccountView => {
  const value = sessionStorage.getItem(VIEW_KEY) as AccountView | null
  return value && value in VIEW_TITLES && views[value] ? value : 'meal'
}

/**
 * The signed-in app. Two buttons in the top bar switch between the meal account and the rent &
 * bills account, which work like separate pages: the sidebar and the page show only that
 * account's sections. The manager also gets a Members button (everyone's registration details).
 * My profile opens from the avatar menu. Within a page, every section is
 * stacked; the sidebar highlights the one being read while scrolling, and a click scrolls to it.
 */
export function ScrollSpyLayout({ views }: { views: AccountViews }) {
  const { signOut } = useApp()
  const { mess, isManager, isCoHost } = useMess()
  const { data: profile } = useLoad(() => profileApi.get(), [])
  const [view, setView] = useState<AccountView>(() => savedView(views))
  const sections = views[view] ?? views.meal
  const [active, setActive] = useState<string | undefined>(sections[0]?.id)
  const [menuAnchor, setMenuAnchor] = useState<HTMLElement | null>(null)

  const openView = (next: AccountView) => {
    setMenuAnchor(null)
    sessionStorage.setItem(VIEW_KEY, next)
    setView(next)
    setActive(views[next]?.[0]?.id)
    window.scrollTo({ top: 0 })
  }

  // A notification opens its page, then scrolls to the place where it is approved.
  const openTarget = ({ view: next, sectionId }: NotificationTarget) => {
    openView(next)
    window.setTimeout(() => document.getElementById(sectionId)?.scrollIntoView({ behavior: 'smooth', block: 'start' }), 300)
  }

  const accountButton = (value: AccountView, label: string, short: string, icon: ReactNode) => (
    <Button
      onClick={() => openView(value)}
      startIcon={icon}
      aria-pressed={view === value}
      sx={{
        borderRadius: 99,
        px: { xs: 1.5, xl: 2 },
        textTransform: 'none',
        fontWeight: 700,
        whiteSpace: 'nowrap',
        color: view === value ? 'primary.main' : 'common.white',
        bgcolor: view === value ? 'common.white' : 'transparent',
        '&:hover': { bgcolor: view === value ? 'common.white' : 'rgba(255,255,255,0.15)' },
      }}
    >
      {/* Full names only on wide screens, so the signed-in name always has room on the right. */}
      <Box component="span" sx={{ display: { xs: 'none', xl: 'inline' } }}>
        {label}
      </Box>
      <Box component="span" sx={{ display: { xs: 'inline', xl: 'none' } }}>
        {short}
      </Box>
    </Button>
  )
  const role = isManager ? 'Manager' : isCoHost ? 'Co-host' : 'Member'

  useEffect(() => {
    const onScroll = () => {
      // At the very bottom the last section is current even if it is short.
      if (window.innerHeight + window.scrollY >= document.body.scrollHeight - 4) {
        setActive(sections[sections.length - 1]?.id)
        return
      }
      let current = sections[0]?.id
      for (const section of sections) {
        const element = document.getElementById(section.id)
        if (element && element.getBoundingClientRect().top <= window.innerHeight * SPY_LINE) current = section.id
      }
      setActive(current)
    }
    onScroll()
    window.addEventListener('scroll', onScroll, { passive: true })
    window.addEventListener('resize', onScroll)
    // Sections grow as their data loads, which moves the others without any scrolling.
    const observer = new ResizeObserver(onScroll)
    observer.observe(document.body)
    return () => {
      window.removeEventListener('scroll', onScroll)
      window.removeEventListener('resize', onScroll)
      observer.disconnect()
    }
  }, [sections])

  const goTo = (id: string) => document.getElementById(id)?.scrollIntoView({ behavior: 'smooth', block: 'start' })

  return (
    <Box sx={{ display: 'flex' }}>
      <AppBar position="fixed" sx={{ zIndex: (theme) => theme.zIndex.drawer + 1, background: 'linear-gradient(90deg, #1d6fd8 0%, #0ea5e9 100%)' }}>
        <Toolbar sx={{ gap: { xs: 1, md: 2, xl: 3 }, px: { xs: 2, md: 3 } }}>
          {/* Left: app name, then the open mess, with clear space between them. */}
          <Typography variant="h6" sx={{ fontWeight: 800, letterSpacing: 0.3, width: { lg: DRAWER_WIDTH - 24 }, flexShrink: 0 }}>
            MessMate
          </Typography>
          {mess && (
            <Box sx={{ display: { xs: 'none', xl: 'flex' }, alignItems: 'center', gap: 1, minWidth: 0 }}>
              <HomeWorkOutlinedIcon fontSize="small" sx={{ opacity: 0.85 }} />
              <Typography variant="subtitle1" noWrap sx={{ fontWeight: 600, maxWidth: 200 }}>
                {mess.name}
              </Typography>
            </Box>
          )}
          {/* The two accounts, like two separate pages. */}
          <Box sx={{ display: 'flex', gap: 0.5, p: 0.5, borderRadius: 99, bgcolor: 'rgba(255,255,255,0.14)', flexShrink: 0 }} role="group" aria-label="Account">
            {accountButton('meal', 'Meal account', 'Meal', <RestaurantIcon fontSize="small" />)}
            {accountButton('rent', 'Rent & bills account', 'Rent & bills', <ReceiptLongIcon fontSize="small" />)}
            {views.members && accountButton('members', 'Members', 'Members', <GroupIcon fontSize="small" />)}
          </Box>
          <Box sx={{ flexGrow: 1 }} />
          {/* Right: month, who is signed in, sign out. */}
          <Box sx={{ bgcolor: 'rgba(255,255,255,0.16)', borderRadius: 99, px: 0.5, flexShrink: 0 }}>
            <MonthPicker />
          </Box>
          {(isManager || isCoHost) && <NotificationBell mode={isManager ? 'manager' : 'co-host'} onOpen={openTarget} />}
          <Divider orientation="vertical" flexItem sx={{ borderColor: 'rgba(255,255,255,0.35)', my: 1.5, display: { xs: 'none', lg: 'block' } }} />
          {/* Whose account this is and their role, so nobody mixes up accounts. */}
          {profile && (
            <ButtonBase
              onClick={(e) => setMenuAnchor(e.currentTarget)}
              aria-label={`Signed in as ${profile.fullName}, ${role}. Open account menu`}
              aria-haspopup="menu"
              sx={{ display: 'flex', alignItems: 'center', gap: 1.25, borderRadius: 2, px: 0.5, py: 0.25, textAlign: 'left', flexShrink: 0 }}
            >
              <Avatar sx={{ width: 38, height: 38, fontSize: 15, fontWeight: 700, bgcolor: ROLE_COLORS[role], border: '2px solid rgba(255,255,255,0.9)' }}>
                {initials(profile.fullName)}
              </Avatar>
              <Box sx={{ display: { xs: 'none', lg: 'flex' }, flexDirection: 'column', lineHeight: 1.15 }}>
                <Typography variant="body2" sx={{ fontWeight: 700, maxWidth: 220, lineHeight: 1.2, whiteSpace: 'nowrap', overflow: 'hidden', textOverflow: 'ellipsis' }} title={profile.fullName}>
                  {firstName(profile.fullName)}
                </Typography>
                <Typography variant="caption" sx={{ opacity: 0.85, lineHeight: 1.2 }}>
                  {role}
                </Typography>
              </Box>
            </ButtonBase>
          )}
          <Menu anchorEl={menuAnchor} open={menuAnchor !== null} onClose={() => setMenuAnchor(null)}>
            <MenuItem onClick={() => openView('profile')}>
              <ListItemIcon>
                <AccountCircleIcon fontSize="small" />
              </ListItemIcon>
              My profile
            </MenuItem>
            <MenuItem
              onClick={() => {
                sessionStorage.removeItem(VIEW_KEY)
                signOut()
              }}
            >
              <ListItemIcon>
                <LogoutIcon fontSize="small" />
              </ListItemIcon>
              Sign out
            </MenuItem>
          </Menu>
        </Toolbar>
      </AppBar>
      <Drawer
        variant="permanent"
        sx={{ width: DRAWER_WIDTH, flexShrink: 0, '& .MuiDrawer-paper': { width: DRAWER_WIDTH, boxSizing: 'border-box' } }}
      >
        <Toolbar />
        <Typography variant="overline" sx={{ px: 2, pt: 2, color: 'text.secondary', fontWeight: 700 }}>
          {VIEW_TITLES[view]}
        </Typography>
        <List component="nav" aria-label="Sections" sx={{ pt: 0 }}>
          {sections.map((section, i) => (
            <Fragment key={section.id}>
              {section.group && section.group !== sections[i - 1]?.group && (
                <ListSubheader disableSticky sx={{ lineHeight: 1, pt: 2, pb: 1, fontSize: 11, fontWeight: 700, letterSpacing: 0.8, textTransform: 'uppercase', color: 'text.secondary' }}>
                  {section.group}
                </ListSubheader>
              )}
              <ListItemButton
                selected={active === section.id}
                aria-current={active === section.id ? 'location' : undefined}
                onClick={() => goTo(section.id)}
                sx={{
                  py: 0.75,
                  pl: section.group ? 3 : 2,
                  borderLeft: 3,
                  borderColor: active === section.id ? 'primary.main' : 'transparent',
                  '&.Mui-selected .MuiListItemText-primary': { fontWeight: 700, color: 'primary.main' },
                  '&.Mui-selected .MuiListItemIcon-root': { color: 'primary.main' },
                }}
              >
                <ListItemIcon sx={{ minWidth: 36 }}>{section.icon}</ListItemIcon>
                <ListItemText primary={section.label} />
              </ListItemButton>
            </Fragment>
          ))}
        </List>
      </Drawer>
      <Box component="main" key={view} sx={{ flexGrow: 1, p: 3, minWidth: 0 }}>
        <Toolbar />
        {sections.map((section, i) => (
          <Box
            key={section.id}
            id={section.id}
            component="section"
            aria-labelledby={`${section.id}-title`}
            sx={{ scrollMarginTop: 80, pb: 5, mb: 5, borderBottom: i < sections.length - 1 ? 1 : 0, borderColor: 'divider' }}
          >
            <Typography id={`${section.id}-title`} variant="h5" sx={{ fontWeight: 700, mb: 2 }}>
              {section.label}
            </Typography>
            {section.content}
          </Box>
        ))}
        {/* Room so the last section can scroll to the top of the screen. */}
        <Box sx={{ height: '40vh' }} />
      </Box>
    </Box>
  )
}
