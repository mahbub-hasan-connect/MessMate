import LogoutIcon from '@mui/icons-material/Logout'
import { Badge, Box, Divider, List, ListItemButton, ListItemIcon, ListItemText, Typography } from '@mui/material'
import { alpha } from '@mui/material/styles'
import type { ReactNode } from 'react'
import { useApp } from '../auth/AppContext'
import { useNavigation, type PageId } from './navigation'
import { useNotifications } from './notifications'

/** The app's name, the person's pages, a small card and Logout. */
export function Sidebar({ menu, card }: { menu: { page: PageId; label: string; icon: ReactNode }[]; card: ReactNode }) {
  const { place, go } = useNavigation()
  const { signOut } = useApp()
  const { unread } = useNotifications()
  return (
    <Box sx={{ position: 'relative', minHeight: '100%', display: 'flex', flexDirection: 'column', background: (t) => `linear-gradient(180deg, ${alpha(t.palette.primary.main, 0.05)}, ${alpha(t.palette.primary.main, 0.12)})` }}>
      <Box component="svg" viewBox="0 0 250 200" preserveAspectRatio="none" aria-hidden sx={{ position: 'absolute', left: 0, bottom: 0, width: '100%', height: 200, pointerEvents: 'none', color: 'primary.main' }}>
        <path d="M0 40c60 0 90 30 130 60s80 20 120 50v50H0z" fill="currentColor" opacity=".12" />
        <path d="M0 110c70 0 110 30 150 50s70 20 100 40H0z" fill="currentColor" opacity=".25" />
      </Box>
      <Box sx={{ pt: 4, pb: 3, textAlign: 'center' }}>
        <Typography sx={{ fontWeight: 800, fontSize: 28, lineHeight: 1.1 }}>MessMate</Typography>
        <Typography variant="caption" color="text.secondary">Eat • Share • Manage</Typography>
      </Box>
      <Divider sx={{ mx: 4, mb: 2.5 }} />
      <List component="nav" aria-label="Pages" sx={{ px: 2, position: 'relative' }}>
        {menu.map(({ page, label, icon }) => (
          <ListItemButton
            key={page}
            selected={place.page === page}
            aria-current={place.page === page ? 'page' : undefined}
            onClick={() => go(page)}
            sx={{
              borderRadius: '12px',
              mb: 1,
              py: 1,
              '&.Mui-selected, &.Mui-selected:hover': { color: 'primary.main', bgcolor: (t) => alpha(t.palette.primary.main, 0.14), boxShadow: (t) => `inset 3px 0 0 ${t.palette.primary.main}`, '& .MuiListItemIcon-root': { color: 'inherit' } },
            }}
          >
            <ListItemIcon sx={{ minWidth: 44, color: 'text.primary' }}>{icon}</ListItemIcon>
            <ListItemText primary={label} slotProps={{ primary: { noWrap: true, sx: { fontWeight: place.page === page ? 700 : 500 } } }} />
            {page === 'notifications' && unread > 0 && <Badge badgeContent={unread} color="error" sx={{ mr: 1.25 }} />}
          </ListItemButton>
        ))}
      </List>
      <Divider sx={{ mx: 4, my: 2 }} />
      <Box sx={{ position: 'relative', mx: 2.5, p: 1.75, borderRadius: '14px', border: 1, borderColor: 'divider', bgcolor: (t) => alpha(t.palette.background.paper, 0.6) }}>{card}</Box>
      <Box sx={{ flexGrow: 1, minHeight: 40 }} />
      <ListItemButton
        onClick={() => {
          window.history.replaceState(null, '', window.location.pathname)
          signOut()
        }}
        sx={{ position: 'relative', flexGrow: 0, borderRadius: '12px', mx: 2, mb: 5 }}
      >
        <ListItemIcon sx={{ minWidth: 44, color: 'text.primary' }}><LogoutIcon /></ListItemIcon>
        <ListItemText primary="Logout" />
      </ListItemButton>
    </Box>
  )
}
