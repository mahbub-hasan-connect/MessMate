import { Alert, Button, Chip, Dialog, DialogActions, DialogContent, DialogTitle, LinearProgress, Stack, Typography } from '@mui/material'
import { messApi } from '../api/endpoints'
import type { Member } from '../api/types'
import { useApp } from '../auth/AppContext'
import { localDate } from '../format'
import { useLoad } from '../useLoad'
import { MemberDocuments } from './DocumentList'
import { ProfileView } from './ProfileView'

/** Everything a member registered with (manager only). */
export function MemberDialog({ member, onClose }: { member: Member; onClose: () => void }) {
  const { messId } = useApp()
  const { data, error } = useLoad(() => messApi.memberDetails(messId!, member.memberId), [messId, member.memberId])

  return (
    <Dialog open onClose={onClose} maxWidth="sm" fullWidth>
      <DialogTitle>{member.fullName}</DialogTitle>
      <DialogContent>
        {error && <Alert severity="error">{error}</Alert>}
        {!data && !error && <LinearProgress />}
        {data && (
          <Stack spacing={2}>
            <Stack direction="row" spacing={1} sx={{ flexWrap: 'wrap', gap: 1 }}>
              <Chip size="small" label={data.role === 'Manager' ? 'Manager' : data.isCoHost ? 'Co-host' : 'Member'} />
              <Chip size="small" label={data.status} color={data.status === 'Active' ? 'success' : 'default'} />
              {data.joinedAtUtc && <Chip size="small" variant="outlined" label={`Joined ${localDate(data.joinedAtUtc)}`} />}
              {data.leftAtUtc && <Chip size="small" variant="outlined" label={`Left ${localDate(data.leftAtUtc)}`} />}
              <Chip size="small" variant="outlined" label={data.acceptedRulesVersion ? `Accepted rules v${data.acceptedRulesVersion}` : 'Rules not accepted'} />
            </Stack>
            {data.profile ? <ProfileView profile={data.profile} /> : <Typography color="text.secondary">No profile submitted.</Typography>}
            {data.status === 'Active' && (
              <div>
                <Typography component="h3" sx={{ fontWeight: 700 }}>Documents</Typography>
                <MemberDocuments messId={messId!} memberId={member.memberId} />
              </div>
            )}
          </Stack>
        )}
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose}>Close</Button>
      </DialogActions>
    </Dialog>
  )
}
