import ArrowForwardIcon from '@mui/icons-material/ArrowForward'
import CheckCircleIcon from '@mui/icons-material/CheckCircle'
import { Box, Button, Card, LinearProgress, Stack, Typography } from '@mui/material'
import type { ReactNode } from 'react'
import { useNavigation, type PageId } from './navigation'
import { NotificationRow } from './NotificationsPage'
import { useNotifications } from './notifications'
import { Panel } from './ui'

/** The buttons beside the greeting. */
export function Shortcuts({ items }: { items: { label: string; icon: ReactNode; page: PageId; tab?: string }[] }) {
  const { go } = useNavigation()
  return (
    <Stack direction="row" sx={{ gap: 1, flexWrap: 'wrap' }}>
      {items.map((s) => (
        <Button key={s.label} variant="outlined" startIcon={s.icon} onClick={() => go(s.page, s.tab)} sx={{ bgcolor: 'background.paper' }}>
          {s.label}
        </Button>
      ))}
    </Stack>
  )
}

/** What the person has to do, from their notifications. */
export function NeedsAttention() {
  const { items, markRead } = useNotifications()
  const { go } = useNavigation()
  const todo = items.filter((i) => i.todo)
  return (
    <Panel title="Needs Your Attention">
      {todo.length === 0 ? (
        <Stack direction="row" sx={{ gap: 1.5, py: 3, justifyContent: 'center', color: 'text.secondary' }}>
          <CheckCircleIcon color="success" />
          Nothing is waiting for you.
        </Stack>
      ) : (
        <Box sx={{ mx: -2 }}>
          {todo.slice(0, 5).map((item) => (
            <NotificationRow key={item.key} item={item} onOpen={() => { markRead(item.key); go(item.page, item.tab) }} />
          ))}
        </Box>
      )}
    </Panel>
  )
}

/** One account: its main number, how far it is, and three facts. The two accounts are never added together. */
export function AccountCard(props: {
  title: string
  icon: ReactNode
  onOpen: () => void
  main: { label: string; value: string; bad: boolean }
  facts: [string, string][]
  progress: number
  progressText: string
}) {
  const over = props.progress > 100
  return (
    <Card variant="outlined" sx={{ p: 2.5 }}>
      <Stack direction="row" sx={{ alignItems: 'center', gap: 1.25, mb: 1.5, color: 'primary.main' }}>
        {props.icon}
        <Typography variant="h6" component="h2" sx={{ fontWeight: 700, flexGrow: 1, fontSize: 18, color: 'text.primary' }}>{props.title}</Typography>
        <Button size="small" endIcon={<ArrowForwardIcon />} onClick={props.onOpen}>Open</Button>
      </Stack>
      <Typography variant="body2" color="text.secondary">{props.main.label}</Typography>
      <Typography sx={{ fontSize: 34, fontWeight: 800, lineHeight: 1.2, color: props.main.bad ? 'error.main' : 'success.main' }}>{props.main.value}</Typography>
      <LinearProgress variant="determinate" value={Math.min(100, props.progress)} aria-label={props.progressText} sx={{ height: 8, borderRadius: '16px', mt: 1.5, mb: 0.5 }} />
      <Typography variant="caption" color={over ? 'error.main' : 'text.secondary'}>{Math.round(props.progress)}% {props.progressText}</Typography>
      <Box sx={{ display: 'grid', gridTemplateColumns: 'repeat(3, minmax(0,1fr))', gap: 1, mt: 2 }}>
        {props.facts.map(([label, value]) => (
          <Box key={label}>
            <Typography variant="caption" color="text.secondary">{label}</Typography>
            <Typography sx={{ fontWeight: 700 }}>{value}</Typography>
          </Box>
        ))}
      </Box>
    </Card>
  )
}
