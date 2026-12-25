import { Box, Card, Typography } from '@mui/material'
import type { Profile } from '../api/types'
import { MyProfileSection } from '../sections/MyProfileSection'
import { MemberAvatar, PageHead, Pill } from './ui'

/** My profile: who I am, my details and changing them. */
export function MyProfilePage({ me, role, messName, note }: { me: Profile; role: string; messName: string; note: string }) {
  return (
    <>
      <PageHead title="My Profile" subtitle={note} />
      <Card variant="outlined" sx={{ mb: 2, p: 3, display: 'flex', flexWrap: 'wrap', alignItems: 'center', gap: 2.5, background: (t) => `linear-gradient(120deg, ${t.palette.primary.main}2b, transparent 70%)` }}>
        <MemberAvatar id={me.userId} name={me.fullName} size={76} />
        <Box sx={{ flexGrow: 1 }}>
          <Typography variant="h5" component="p" sx={{ fontWeight: 800 }}>
            {me.fullName}
          </Typography>
          <Typography color="text.secondary">
            {messName}
            {me.institution && ` · ${me.institution}`}
          </Typography>
        </Box>
        <Pill label={role} tone={role === 'Member' ? 'green' : 'orange'} />
      </Card>
      <MyProfileSection />
    </>
  )
}
