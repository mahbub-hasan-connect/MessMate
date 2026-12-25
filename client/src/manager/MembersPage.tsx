import AddIcon from '@mui/icons-material/Add'
import CheckCircleIcon from '@mui/icons-material/CheckCircle'
import GroupsIcon from '@mui/icons-material/Groups'
import MoreVertIcon from '@mui/icons-material/MoreVert'
import StarIcon from '@mui/icons-material/StarOutlined'
import { Box, Button, ButtonBase, Dialog, DialogActions, DialogContent, DialogTitle, Divider, Grid, IconButton, Menu, MenuItem, Stack, TextField, Typography } from '@mui/material'
import { useState } from 'react'
import { messApi, profileApi } from '../api/endpoints'
import type { Member } from '../api/types'
import { useApp } from '../auth/AppContext'
import { MemberDialog } from '../components/MemberDialog'
import { InviteCard } from '../components/InviteCard'
import { ProfileView } from '../components/ProfileView'
import { localDate, taka, todayIso } from '../format'
import { useManager } from './data'
import { JoinRequests } from './JoinRequests'
import { useNavigation } from '../shell/navigation'
import { AskDialog, cardGrid, Donut, MemberAvatar, NumberCard, PageHead, Panel, Pill, type Question } from '../shell/ui'

/** Who lives in the mess: details, co-hosts, meal balance, who still owes rent, and profile changes to approve. */
export function MembersPage() {
  const { messId } = useApp()
  const { data, act } = useManager()
  const { place, go } = useNavigation()
  const [adding, setAdding] = useState(place.tab === 'add')
  const [search, setSearch] = useState(place.search ?? '')
  const [onlyCoHosts, setOnlyCoHosts] = useState(false)
  const [open, setOpen] = useState<Member | null>(null)
  const [menu, setMenu] = useState<{ anchor: HTMLElement; member: Member } | null>(null)
  const [question, setQuestion] = useState<Question | null>(null)
  const { members, changes, billRows, meal } = data

  const coHosts = members.filter((m) => m.isCoHost)
  const joined = members.filter((m) => m.joinedAtUtc && localDate(m.joinedAtUtc).slice(0, 7) === todayIso().slice(0, 7))
  const shown = members.filter((m) => (!onlyCoHosts || m.isCoHost) && m.fullName.toLowerCase().includes(search.trim().toLowerCase()))
  const due = billRows.filter((r) => r.due > 0).length
  const paid = billRows.filter((r) => r.due <= 0 && r.total > 0).length

  return (
    <>
      <PageHead title="Members" subtitle="Manage your mess members.">
        <Button variant="contained" size="large" endIcon={<AddIcon />} onClick={() => setAdding(true)}>
          Invite Member
        </Button>
      </PageHead>

      <JoinRequests />

      <Box sx={cardGrid(3)}>
        <NumberCard tone="blue" icon={<GroupsIcon />} label="Total Members" value={members.length} hint="Active in the mess now" onClick={() => { setOnlyCoHosts(false); setSearch('') }} />
        <NumberCard tone="green" icon={<CheckCircleIcon />} label="Joined This Month" value={joined.length} hint={joined.map((m) => m.fullName).join(', ') || 'Nobody new'} />
        <NumberCard tone="purple" icon={<StarIcon />} label="Co-hosts" value={coHosts.length} hint={coHosts.map((m) => m.fullName).join(', ') || 'Nobody yet'} onClick={() => setOnlyCoHosts((v) => !v)} selected={onlyCoHosts} />
      </Box>

      {changes.length > 0 && (
        <Box sx={{ mb: 2 }}>
          <Panel title={`Profile changes waiting for you (${changes.length})`}>
            <Stack spacing={2} divider={<Divider />}>
              {changes.map((change) => (
                <Box key={change.requestId}>
                  <Typography sx={{ fontWeight: 600, mb: 1 }}>
                    {members.find((m) => m.memberId === change.memberId)?.fullName ?? 'A member'} · asked on {localDate(change.requestedAtUtc)}
                  </Typography>
                  <Grid container spacing={2}>
                    <Grid size={{ xs: 12, md: 6 }}>
                      <Typography variant="body2" color="text.secondary">Now</Typography>
                      {change.current ? <ProfileView profile={change.current} /> : <Typography>—</Typography>}
                    </Grid>
                    <Grid size={{ xs: 12, md: 6 }}>
                      <Typography variant="body2" color="text.secondary">Requested (changes in bold)</Typography>
                      <ProfileView profile={change.requested} compare={change.current} />
                    </Grid>
                  </Grid>
                  <Stack direction="row" spacing={1} sx={{ mt: 1 }}>
                    <Button variant="contained" size="small" onClick={() => act(() => profileApi.decide(messId!, change.requestId, true), 'Profile change approved.')}>Approve</Button>
                    <Button color="error" size="small" onClick={() => act(() => profileApi.decide(messId!, change.requestId, false), 'Profile change rejected.')}>Reject</Button>
                  </Stack>
                </Box>
              ))}
            </Stack>
          </Panel>
        </Box>
      )}

      <Box sx={{ display: 'grid', gap: 2, gridTemplateColumns: { xs: 'minmax(0,1fr)', lg: 'minmax(0,1.6fr) minmax(0,1fr)' }, alignItems: 'start' }}>
        <Panel
          title="Members List"
          action={<TextField size="small" type="search" placeholder="Search member..." value={search} onChange={(e) => setSearch(e.target.value)} slotProps={{ htmlInput: { 'aria-label': 'Search member' } }} sx={{ width: 190 }} />}
        >
          {shown.length === 0 && <Typography color="text.secondary" sx={{ py: 3, textAlign: 'center' }}>Nobody matches.</Typography>}
          <Stack divider={<Divider />}>
            {shown.map((m) => {
              const balance = meal.members.find((x) => x.memberId === m.memberId)?.balance
              return (
                <Stack key={m.memberId} direction="row" sx={{ alignItems: 'center', gap: 1 }}>
                  <ButtonBase onClick={() => setOpen(m)} sx={{ flexGrow: 1, minWidth: 0, display: 'flex', gap: 1.75, px: 1, py: 1.25, borderRadius: '10px', textAlign: 'left', '&:hover': { bgcolor: 'action.hover' } }}>
                    <MemberAvatar id={m.memberId} name={m.fullName} size={44} />
                    <Box sx={{ flexGrow: 1, minWidth: 0 }}>
                      <Typography noWrap sx={{ fontWeight: 700 }}>{m.fullName}</Typography>
                      <Typography variant="caption" color="text.secondary">
                        {m.role === 'Manager' ? 'Manager' : m.isCoHost ? 'Co-host' : 'Member'} · since {localDate(m.joinedAtUtc)}
                      </Typography>
                    </Box>
                    <Box sx={{ display: { xs: 'none', sm: 'block' } }}>
                      <Pill label="Active" tone="green" />
                    </Box>
                    <Box sx={{ textAlign: 'right', minWidth: 92 }}>
                      <Typography sx={{ fontWeight: 700, color: balance !== undefined && balance < 0 ? 'error.main' : undefined }}>{balance === undefined ? '–' : taka(balance)}</Typography>
                      <Typography variant="caption" color="text.secondary">meal balance</Typography>
                    </Box>
                  </ButtonBase>
                  <IconButton size="small" disabled={m.role === 'Manager'} aria-label={`More for ${m.fullName}`} onClick={(e) => setMenu({ anchor: e.currentTarget, member: m })}>
                    <MoreVertIcon fontSize="small" />
                  </IconButton>
                </Stack>
              )
            })}
          </Stack>
        </Panel>
        <Panel title="Rent & Bills Paid" action={<Button size="small" onClick={() => go('rent-bills', 'due')}>Who owes?</Button>}>
          <Donut
            empty="No bills this month yet."
            unit={(v) => String(v)}
            slices={[
              { name: 'Paid', value: paid },
              { name: 'Due', value: due },
            ]}
          />
        </Panel>
      </Box>

      <Menu anchorEl={menu?.anchor} open={menu !== null} onClose={() => setMenu(null)}>
        <MenuItem onClick={() => { setOpen(menu!.member); setMenu(null) }}>See details</MenuItem>
        <MenuItem
          onClick={() => {
            const m = menu!.member
            setMenu(null)
            void act(() => messApi.setCoHost(messId!, m.memberId, !m.isCoHost), m.isCoHost ? `${m.fullName} is no longer a co-host.` : `${m.fullName} is now a co-host.`)
          }}
        >
          {menu?.member.isCoHost ? 'Remove as co-host' : 'Make co-host'}
        </MenuItem>
        <MenuItem
          sx={{ color: 'error.main' }}
          onClick={() => {
            const m = menu!.member
            setMenu(null)
            setQuestion({
              title: `Remove ${m.fullName}?`,
              text: 'They leave the mess. Their past meals, deposits and bills stay in the records.',
              button: 'Remove member',
              onYes: () => void act(() => messApi.remove(messId!, m.memberId), `${m.fullName} has left the mess.`),
            })
          }}
        >
          Remove from mess
        </MenuItem>
      </Menu>
      <Dialog open={adding} onClose={() => setAdding(false)} maxWidth="sm" fullWidth>
        <DialogTitle sx={{ fontWeight: 700 }}>Invite a member</DialogTitle>
        <DialogContent>
          <InviteCard plain />
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setAdding(false)}>Done</Button>
        </DialogActions>
      </Dialog>
      {open && <MemberDialog member={open} onClose={() => setOpen(null)} />}
      <AskDialog question={question} onClose={() => setQuestion(null)} />
    </>
  )
}
