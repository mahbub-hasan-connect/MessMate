import AddIcon from '@mui/icons-material/Add'
import { Button } from '@mui/material'
import { useState } from 'react'
import { bazarApi } from '../api/endpoints'
import { useApp } from '../auth/AppContext'
import { AddBazarDialog } from '../components/AddBazarDialog'
import { BazarBoard } from '../shell/BazarBoard'
import { useNavigation } from '../shell/navigation'
import { PageHead } from '../shell/ui'
import { useManager } from './data'

/** Bazar of the whole mess; the manager approves everything and can add bazar for anyone. */
export function ManagerBazarPage() {
  const { messId, year, month } = useApp()
  const { data, act } = useManager()
  const { place } = useNavigation()
  const [adding, setAdding] = useState(place.tab === 'add')
  return (
    <>
      <PageHead title="Bazar" subtitle="Track grocery and daily expenses.">
        <Button variant="contained" color="secondary" size="large" endIcon={<AddIcon />} onClick={() => setAdding(true)}>
          Add Expense
        </Button>
      </PageHead>
      <BazarBoard data={data} act={act} mayDecide={() => true} />
      <AddBazarDialog
        key={`${year}-${month}`}
        open={adding}
        chooseBuyer
        onClose={() => setAdding(false)}
        onSave={async (date, note, lines, buyer) => {
          // An error stays in the dialog, so what was typed is not lost.
          await bazarApi.create(messId!, date, note, lines, buyer)
          setAdding(false)
          await act(async () => {}, 'Bazar added. Approve it below to count it.')
        }}
      />
    </>
  )
}
