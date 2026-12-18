import NotificationsIcon from '@mui/icons-material/Notifications'
import PersonOutlineIcon from '@mui/icons-material/PersonOutlined'
import ShoppingBasketOutlinedIcon from '@mui/icons-material/ShoppingBasketOutlined'
import { Badge, Box, IconButton, ListItemIcon, ListItemText, Menu, MenuItem, Typography } from '@mui/material'
import { useEffect, useState } from 'react'
import { bazarApi, messApi, profileApi } from '../api/endpoints'
import { onApprovalsChanged } from '../approvals'
import { useApp } from '../auth/AppContext'
import { money, monthLabel } from '../format'
import { useLoad } from '../useLoad'

/** Where a notification leads: a page (view) of the app and the section to scroll to. */
export type NotificationTarget = { view: 'meal' | 'members'; sectionId: string }

/** How often the bell asks the server again, so new requests show up without reloading the page. */
const REFRESH_MS = 30_000

/**
 * The manager's bell in the top bar: everything waiting for the manager's approval (profile changes and
 * bazar entries of the selected month), with a red count. Clicking an item opens the page where it is approved.
 */
export function NotificationBell({ onOpen }: { onOpen: (target: NotificationTarget) => void }) {
  const { messId, year, month } = useApp()
  const { data: changes, reload: reloadChanges } = useLoad(() => profileApi.pendingChanges(messId!), [messId])
  const { data: bazar, reload: reloadBazar } = useLoad(() => bazarApi.month(messId!, year, month), [messId, year, month])
  const { data: members } = useLoad(() => messApi.members(messId!), [messId])
  const [anchor, setAnchor] = useState<HTMLElement | null>(null)

  useEffect(() => {
    const timer = window.setInterval(() => {
      void reloadChanges()
      void reloadBazar()
    }, REFRESH_MS)
    const stop = onApprovalsChanged(() => {
      void reloadChanges()
      void reloadBazar()
    })
    return () => {
      window.clearInterval(timer)
      stop()
    }
  }, [reloadChanges, reloadBazar])

  const nameOf = (memberId: string) => members?.find((m) => m.memberId === memberId)?.fullName ?? 'A member'
  const pendingBazar = (bazar?.entries ?? []).filter((e) => e.status === 'Pending')
  const items = [
    ...(changes ?? []).map((c) => ({
      key: c.requestId,
      icon: <PersonOutlineIcon fontSize="small" />,
      title: `${c.requested.fullName || nameOf(c.memberId)} changed their profile`,
      detail: 'Waiting for your approval',
      target: { view: 'members', sectionId: 'profile-changes' } as NotificationTarget,
    })),
    ...pendingBazar.map((e) => ({
      key: e.entryId,
      icon: <ShoppingBasketOutlinedIcon fontSize="small" />,
      title: `Bazar by ${e.buyerName}: ${money(e.total)}`,
      detail: `${e.date} · waiting for your approval`,
      target: { view: 'meal', sectionId: 'bazar' } as NotificationTarget,
    })),
  ]

  const open = (target: NotificationTarget) => {
    setAnchor(null)
    onOpen(target)
  }

  return (
    <>
      <IconButton
        color="inherit"
        aria-label={`Notifications: ${items.length} waiting for approval`}
        onClick={(e) => {
          setAnchor(e.currentTarget)
          void reloadChanges()
          void reloadBazar()
        }}
      >
        <Badge badgeContent={items.length} color="error">
          <NotificationsIcon />
        </Badge>
      </IconButton>
      <Menu
        anchorEl={anchor}
        open={anchor !== null}
        onClose={() => setAnchor(null)}
        slotProps={{ paper: { sx: { width: 340, maxWidth: '90vw' } } }}
      >
        <Box sx={{ px: 2, py: 1 }}>
          <Typography variant="subtitle1" sx={{ fontWeight: 700 }}>
            Notifications
          </Typography>
          <Typography variant="caption" color="text.secondary">
            Waiting for your approval · bazar of {monthLabel(year, month)}
          </Typography>
        </Box>
        {items.length === 0 ? (
          <Typography variant="body2" color="text.secondary" sx={{ px: 2, pb: 1.5 }}>
            Nothing is waiting for you.
          </Typography>
        ) : (
          items.map((item) => (
            <MenuItem key={item.key} onClick={() => open(item.target)} sx={{ whiteSpace: 'normal', alignItems: 'flex-start', py: 1 }}>
              <ListItemIcon sx={{ mt: 0.5 }}>{item.icon}</ListItemIcon>
              <ListItemText primary={item.title} secondary={item.detail} slotProps={{ primary: { variant: 'body2', sx: { fontWeight: 600 } } }} />
            </MenuItem>
          ))
        )}
      </Menu>
    </>
  )
}
