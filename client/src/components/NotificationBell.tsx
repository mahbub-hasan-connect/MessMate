import BlockIcon from '@mui/icons-material/Block'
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
import { useMess } from '../useMess'

/** Where a notification leads: a page (view) of the app and the section to scroll to. */
export type NotificationTarget = { view: 'meal' | 'members' | 'profile'; sectionId: string }

/** Whose bell it is: the manager approves everything; a co-host approves bazar (not their own). */
export type BellMode = 'manager' | 'co-host'

/** How often the bell asks the server again, so new requests show up without reloading the page. */
const REFRESH_MS = 30_000

/**
 * The bell in the top bar, with a red count; clicking an item opens the page where it is handled.
 * - Manager: everything waiting for the manager's approval (profile changes and bazar of the selected month).
 * - Co-host: bazar of the selected month waiting for approval (others' bazar is theirs to approve; their own
 *   waits for the manager or another co-host), rejected bazar (with the reason), and their own profile change
 *   while it waits.
 */
export function NotificationBell({ mode, onOpen }: { mode: BellMode; onOpen: (target: NotificationTarget) => void }) {
  const { messId, year, month } = useApp()
  const isManager = mode === 'manager'
  const { mess } = useMess()
  const { data: changes, reload: reloadChanges } = useLoad(
    async () => (isManager ? profileApi.pendingChanges(messId!) : []),
    [messId, isManager],
  )
  const { data: myProfile, reload: reloadMine } = useLoad(
    async () => (isManager ? null : profileApi.mine(messId!)),
    [messId, isManager],
  )
  const { data: bazar, reload: reloadBazar } = useLoad(() => bazarApi.month(messId!, year, month), [messId, year, month])
  const { data: members } = useLoad(() => messApi.members(messId!), [messId])
  const [anchor, setAnchor] = useState<HTMLElement | null>(null)

  useEffect(() => {
    const timer = window.setInterval(() => {
      void reloadChanges()
      void reloadMine()
      void reloadBazar()
    }, REFRESH_MS)
    const stop = onApprovalsChanged(() => {
      void reloadChanges()
      void reloadMine()
      void reloadBazar()
    })
    return () => {
      window.clearInterval(timer)
      stop()
    }
  }, [reloadChanges, reloadMine, reloadBazar])

  const nameOf = (memberId: string) => members?.find((m) => m.memberId === memberId)?.fullName ?? 'A member'
  const pendingBazar = (bazar?.entries ?? []).filter((e) => e.status === 'Pending')
  const rejectedBazar = (bazar?.entries ?? []).filter((e) => e.status === 'Rejected')
  // The co-host's bazar list is the "Bazar entry" section; the manager's is "Bazar".
  const bazarTarget: NotificationTarget = { view: 'meal', sectionId: isManager ? 'bazar' : 'bazar-entry' }
  const items = isManager ? [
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
      target: bazarTarget,
    })),
  ] : [
    ...(myProfile?.pendingChange
      ? [{
          key: 'my-profile-change',
          icon: <PersonOutlineIcon fontSize="small" />,
          title: 'Your profile change',
          detail: 'Waiting for the manager’s approval',
          target: { view: 'profile', sectionId: 'my-profile' } as NotificationTarget,
        }]
      : []),
    ...rejectedBazar.map((e) => ({
      key: e.entryId,
      icon: <BlockIcon fontSize="small" color="error" />,
      title: `Bazar by ${e.buyerName} rejected: ${money(e.total)}`,
      detail: `${e.date}${e.decisionNote ? ` · ${e.decisionNote}` : ''}`,
      target: bazarTarget,
    })),
    ...pendingBazar.map((e) => ({
      key: e.entryId,
      icon: <ShoppingBasketOutlinedIcon fontSize="small" />,
      title: `Bazar by ${e.buyerName}: ${money(e.total)}`,
      detail: e.buyerMemberId === mess?.myMemberId
        ? `${e.date} · your bazar, waiting for the manager or another co-host`
        : `${e.date} · waiting for your approval`,
      target: bazarTarget,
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
        aria-label={`Notifications: ${items.length}`}
        onClick={(e) => {
          setAnchor(e.currentTarget)
          void reloadChanges()
          void reloadMine()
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
            {isManager ? 'Waiting for your approval' : 'Bazar to approve and your requests'} · bazar of {monthLabel(year, month)}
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
