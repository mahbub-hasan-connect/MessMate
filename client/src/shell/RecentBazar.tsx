import ArrowForwardIcon from '@mui/icons-material/ArrowForward'
import ShoppingBasketIcon from '@mui/icons-material/ShoppingBasketOutlined'
import { Box, Button, ButtonBase, Typography } from '@mui/material'
import type { BazarEntry } from '../api/types'
import { taka } from '../format'
import { useNavigation } from './navigation'
import { Panel, Pill } from './ui'

/** The last few of these bazar entries; each opens on the Bazar page. */
export function RecentBazar({ title, entries }: { title: string; entries: BazarEntry[] }) {
  const { go } = useNavigation()
  const latest = [...entries].sort((a, b) => b.date.localeCompare(a.date)).slice(0, 4)
  return (
    <Panel
      title={title}
      action={
        <Button size="small" endIcon={<ArrowForwardIcon />} onClick={() => go('bazar')}>
          View All
        </Button>
      }
    >
      {latest.length === 0 && <Typography color="text.secondary">No bazar this month yet.</Typography>}
      {latest.map((e) => (
        <ButtonBase
          key={e.entryId}
          onClick={() => go('bazar', undefined, e.lines[0]?.itemName)}
          sx={{ width: '100%', display: 'flex', gap: 1.75, px: 1, py: 1.1, borderRadius: '10px', textAlign: 'left', '&:hover': { bgcolor: 'action.hover' } }}
        >
          <Box sx={{ width: 40, height: 40, borderRadius: '10px', display: 'grid', placeItems: 'center', color: 'primary.main', bgcolor: 'action.hover', flexShrink: 0 }}>
            <ShoppingBasketIcon fontSize="small" />
          </Box>
          <Box sx={{ flexGrow: 1, minWidth: 0 }}>
            <Typography noWrap sx={{ fontWeight: 600 }}>
              {e.lines.map((l) => l.itemName).join(', ')}
            </Typography>
            <Typography variant="caption" color="text.secondary">
              by {e.buyerName} · {e.date}
            </Typography>
          </Box>
          {e.status !== 'Approved' && <Pill label={e.status} tone={e.status === 'Pending' ? 'orange' : 'red'} />}
          <Typography sx={{ fontWeight: 700 }}>{taka(e.total)}</Typography>
        </ButtonBase>
      ))}
    </Panel>
  )
}
