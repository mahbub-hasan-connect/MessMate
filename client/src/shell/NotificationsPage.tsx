import BellIcon from '@mui/icons-material/NotificationsActive'
import CancelIcon from '@mui/icons-material/Cancel'
import CheckCircleIcon from '@mui/icons-material/CheckCircle'
import ChevronRightIcon from '@mui/icons-material/ChevronRight'
import GroupAddIcon from '@mui/icons-material/GroupAdd'
import PersonIcon from '@mui/icons-material/ManageAccounts'
import ReceiptIcon from '@mui/icons-material/ReceiptLong'
import SavingsIcon from '@mui/icons-material/Savings'
import ShoppingBasketIcon from '@mui/icons-material/ShoppingBasket'
import { Box, Button, ButtonBase, Card, Stack, ToggleButton, ToggleButtonGroup, Typography } from '@mui/material'
import { alpha, useTheme } from '@mui/material/styles'
import { useState, type ReactNode } from 'react'
import { useNavigation } from './navigation'
import { useNotifications, whenLabel, type NoticeKind, type NotificationItem } from './notifications'
import { PageHead } from './ui'

const LOOK: Record<NoticeKind, { icon: ReactNode; color: 'success' | 'warning' | 'error' | 'info' }> = {
  bazar: { icon: <ShoppingBasketIcon />, color: 'warning' },
  profile: { icon: <PersonIcon />, color: 'info' },
  rent: { icon: <ReceiptIcon />, color: 'warning' },
  balance: { icon: <SavingsIcon />, color: 'error' },
  joined: { icon: <GroupAddIcon />, color: 'info' },
  done: { icon: <CheckCircleIcon />, color: 'success' },
  removed: { icon: <CancelIcon />, color: 'error' },
}

/** One line of the list; a click marks it as read and opens where it belongs. */
export function NotificationRow({ item, onOpen }: { item: NotificationItem; onOpen: () => void }) {
  const theme = useTheme()
  const { icon, color } = LOOK[item.kind]
  const tint = theme.palette[color].main
  return (
    <ButtonBase onClick={onOpen} sx={{ width: '100%', display: 'flex', gap: 2, px: 2, py: 1.5, textAlign: 'left', bgcolor: item.unread ? alpha(tint, 0.06) : undefined, '&:hover': { bgcolor: 'action.hover' }, '&:hover .arrow': { transform: 'translateX(4px)' } }}>
      <Box sx={{ width: 44, height: 44, borderRadius: '50%', display: 'grid', placeItems: 'center', flexShrink: 0, color: tint, bgcolor: alpha(tint, 0.15) }}>{icon}</Box>
      <Box sx={{ flexGrow: 1, minWidth: 0 }}>
        <Typography sx={{ fontWeight: item.unread ? 800 : 600 }}>{item.title}</Typography>
        <Typography variant="body2" color="text.secondary" sx={{ overflowWrap: 'anywhere' }}>{item.detail}</Typography>
      </Box>
      <Typography variant="caption" color="text.secondary" sx={{ flexShrink: 0 }}>{whenLabel(item.at)}</Typography>
      <ChevronRightIcon className="arrow" fontSize="small" sx={{ color: 'text.secondary', transition: 'transform .15s' }} />
    </ButtonBase>
  )
}

export function NotificationsPage() {
  const { items, unread, markRead, markAllRead } = useNotifications()
  const { go } = useNavigation()
  const [filter, setFilter] = useState<'all' | 'unread' | 'todo'>('all')
  const shown = items.filter((i) => filter === 'all' || (filter === 'unread' ? i.unread : i.todo))
  const todo = items.filter((i) => i.todo).length

  return (
    <>
      <PageHead title="Notifications" subtitle="Stay updated with important alerts.">
        <Button variant="contained" size="large" disabled={unread === 0} onClick={markAllRead}>
          Mark All as Read
        </Button>
      </PageHead>
      <ToggleButtonGroup size="small" exclusive value={filter} onChange={(_, v) => v && setFilter(v)} aria-label="Show" sx={{ mb: 2 }}>
        <ToggleButton value="all">All</ToggleButton>
        <ToggleButton value="unread">Unread ({unread})</ToggleButton>
        <ToggleButton value="todo">To do ({todo})</ToggleButton>
      </ToggleButtonGroup>
      <Box sx={{ display: 'grid', gap: 2, gridTemplateColumns: { xs: 'minmax(0,1fr)', lg: 'minmax(0,2fr) minmax(0,1fr)' }, alignItems: 'start' }}>
        <Card variant="outlined">
          <Stack divider={<Box sx={{ borderBottom: 1, borderColor: 'divider' }} />}>
            {shown.length === 0 && <Typography color="text.secondary" sx={{ py: 6, textAlign: 'center' }}>Nothing here.</Typography>}
            {shown.map((item) => (
              <NotificationRow key={item.key} item={item} onOpen={() => { markRead(item.key); go(item.page, item.tab) }} />
            ))}
          </Stack>
        </Card>
        <Card variant="outlined" sx={{ p: 4, textAlign: 'center', bgcolor: (t) => alpha(t.palette.primary.main, 0.09) }}>
          <BellIcon
            sx={{
              fontSize: 84,
              color: '#e8963a',
              transformOrigin: 'top center',
              '@keyframes ring': { '0%,60%,100%': { transform: 'rotate(0)' }, '10%,30%': { transform: 'rotate(12deg)' }, '20%,40%': { transform: 'rotate(-12deg)' } },
              animation: unread > 0 ? 'ring 2.4s ease-in-out infinite' : undefined,
              '@media (prefers-reduced-motion: reduce)': { animation: 'none' },
            }}
          />
          <Typography variant="h6" sx={{ fontWeight: 800 }}>{unread === 0 ? 'All Caught Up!' : `${unread} new for you`}</Typography>
          <Typography variant="body2" color="text.secondary">
            {unread === 0 ? 'No new notifications at the moment.' : 'Click one to open it.'}
            {unread === 0 && todo > 0 && ` ${todo} ${todo === 1 ? 'thing still needs' : 'things still need'} you.`}
          </Typography>
        </Card>
      </Box>
    </>
  )
}
