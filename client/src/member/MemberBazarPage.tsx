import AddIcon from '@mui/icons-material/Add'
import CartIcon from '@mui/icons-material/ShoppingCart'
import { Box, Button, Tab, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Tabs, Typography } from '@mui/material'
import { useState } from 'react'
import { bazarApi } from '../api/endpoints'
import type { BazarEntry, BazarStatus } from '../api/types'
import { useApp } from '../auth/AppContext'
import { AddBazarDialog } from '../components/AddBazarDialog'
import { longDate, taka } from '../format'
import { BazarBoard } from '../shell/BazarBoard'
import { useNavigation } from '../shell/navigation'
import { gridTable, PageHead, Panel, Pill, SideCard, withSide } from '../shell/ui'
import { useMess } from '../useMess'
import { useMember } from './data'

const TONE = { Approved: 'green', Pending: 'orange', Rejected: 'red' } as const

/** The bazar the member bought. A co-host also sees and approves everyone's (not their own). */
export function MemberBazarPage() {
  const { messId, year, month } = useApp()
  const { data, act } = useMember()
  const { mess, isCoHost } = useMess()
  const { place } = useNavigation()
  const [adding, setAdding] = useState(place.tab === 'add')
  const [tab, setTab] = useState(place.tab === 'Pending' ? 'everyone' : 'mine')
  const mine = data.bazar.entries.filter((e) => e.buyerMemberId === mess?.myMemberId)

  return (
    <>
      <PageHead title="My Bazar" subtitle="Your bazar entries">
        <Button variant="contained" startIcon={<AddIcon />} onClick={() => setAdding(true)}>
          Add Bazar Entry
        </Button>
      </PageHead>
      {isCoHost && (
        <Tabs value={tab} onChange={(_, v) => setTab(v)} sx={{ mb: 2.5, borderBottom: 1, borderColor: 'divider' }}>
          <Tab value="mine" label="My bazar" />
          <Tab value="everyone" label="Everyone’s bazar (co-host)" />
        </Tabs>
      )}
      {tab === 'everyone' && isCoHost ? <BazarBoard data={data} act={act} mayDecide={(e) => e.buyerMemberId !== mess?.myMemberId} /> : <Mine entries={mine} startSearch={place.search ?? ''} />}
      <AddBazarDialog
        key={`${year}-${month}`}
        open={adding}
        chooseBuyer={isCoHost}
        onClose={() => setAdding(false)}
        onSave={async (date, note, lines, buyer) => {
          // An error stays in the dialog, so what was typed is not lost.
          await bazarApi.create(messId!, date, note, lines, buyer)
          setAdding(false)
          await act(async () => {}, 'Bazar added. It counts after approval.')
        }}
      />
    </>
  )
}

function Mine({ entries, startSearch }: { entries: BazarEntry[]; startSearch: string }) {
  const [search, setSearch] = useState(startSearch)
  const of = (s: BazarStatus) => entries.filter((e) => e.status === s)
  const sum = (list: BazarEntry[]) => list.reduce((total, e) => total + e.total, 0)
  const words = search.trim().toLowerCase()
  const shown = entries.filter((e) => !words || e.lines.some((l) => l.itemName.toLowerCase().includes(words))).sort((a, b) => b.date.localeCompare(a.date))

  return (
    <Box sx={withSide}>
      <Panel>
        <TableContainer sx={gridTable}>
          <Table size="small">
            <TableHead>
              <TableRow>
                <TableCell>Date</TableCell>
                <TableCell>Item</TableCell>
                <TableCell>Amount</TableCell>
                <TableCell>Status</TableCell>
              </TableRow>
            </TableHead>
            <TableBody>
              {shown.length === 0 && (
                <TableRow>
                  <TableCell colSpan={4} sx={{ textAlign: 'center', color: 'text.secondary', py: 4 }}>{entries.length === 0 ? 'You have not done any bazar this month.' : 'Nothing matches.'}</TableCell>
                </TableRow>
              )}
              {shown.map((e) => (
                <TableRow key={e.entryId} hover>
                  <TableCell sx={{ whiteSpace: { sm: 'nowrap' } }}>{longDate(e.date)}</TableCell>
                  <TableCell>
                    {e.lines.map((l) => l.itemName).join(', ')}
                    <Typography variant="caption" component="div" color="text.secondary">{e.lines.map((l) => `${l.quantity} ${l.unit} ${taka(l.lineTotal)}`).join(' · ')}</Typography>
                    {e.decisionNote && <Typography variant="caption" component="div" color="error.main">Reason: {e.decisionNote}</Typography>}
                  </TableCell>
                  <TableCell sx={{ whiteSpace: 'nowrap' }}>{taka(e.total)}</TableCell>
                  <TableCell><Pill label={e.status} tone={TONE[e.status]} /></TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        </TableContainer>
        {search && <Button size="small" sx={{ mt: 1 }} onClick={() => setSearch('')}>Showing “{search}” · Show all</Button>}
      </Panel>
      <SideCard tone="purple" icon={<CartIcon />} title={<>Total Spent<br /><Box component="span" sx={{ fontSize: 28 }}>{taka(sum(of('Approved')))}</Box></>} art={<Basket />}>
        <Typography variant="body2">(This Month)</Typography>
        {of('Pending').length > 0 && <Typography variant="body2" sx={{ mt: 1 }}>{taka(sum(of('Pending')))} more is waiting for approval</Typography>}
      </SideCard>
    </Box>
  )
}

/** A basket of vegetables. */
function Basket() {
  return (
    <Box component="svg" viewBox="0 0 150 100" aria-hidden sx={{ position: 'absolute', right: 18, bottom: 0, width: 140 }}>
      <g strokeLinecap="round" strokeWidth="15" fill="none">
        <path d="M38 48 28 24" stroke="#e8772e" /><path d="M60 46 56 16" stroke="#3f9a57" /><path d="M82 46 86 20" stroke="#e8772e" />
        <path d="M104 48 114 22" stroke="#6b4fb3" /><path d="M121 52 134 34" stroke="#3f9a57" />
      </g>
      <circle cx="46" cy="44" r="13" fill="#d8483c" /><circle cx="72" cy="42" r="12" fill="#f2b632" /><circle cx="96" cy="44" r="13" fill="#d8483c" />
      <path d="M14 50h122l-12 50H26z" fill="#f3a63c" /><path d="M8 44h134v12H8z" fill="#d98422" rx="4" />
      <path d="M44 62v30M64 62v30M84 62v30M104 62v30M24 76h102" stroke="#d98422" strokeWidth="4" />
    </Box>
  )
}
