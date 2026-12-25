import AddIcon from '@mui/icons-material/Add'
import EditCalendarIcon from '@mui/icons-material/EditCalendarOutlined'
import PaymentsIcon from '@mui/icons-material/PaymentsOutlined'
import ReceiptIcon from '@mui/icons-material/ReceiptLongOutlined'
import RestaurantIcon from '@mui/icons-material/Restaurant'
import WalletIcon from '@mui/icons-material/AccountBalanceWallet'
import { Box } from '@mui/material'
import type { ComponentProps } from 'react'
import { money, monthLabel, taka } from '../format'
import { AccountCard, NeedsAttention, Shortcuts } from '../shell/DashboardParts'
import { useNavigation } from '../shell/navigation'
import { RecentBazar } from '../shell/RecentBazar'
import { PageHead } from '../shell/ui'
import { useMess } from '../useMess'
import { useManager } from './data'

const SHORTCUTS: ComponentProps<typeof Shortcuts>['items'] = [
  { label: 'Add expense', icon: <AddIcon />, page: 'bazar', tab: 'add' },
  { label: 'Enter meals', icon: <EditCalendarIcon />, page: 'meal-account', tab: 'meals' },
  { label: 'Meal deposit', icon: <PaymentsIcon />, page: 'meal-account', tab: 'deposits' },
  { label: 'Rent payment', icon: <ReceiptIcon />, page: 'rent-bills', tab: 'deposits' },
]

/** The first page: the two accounts side by side (never added together), what needs doing, and shortcuts. */
export function DashboardPage() {
  const { data } = useManager()
  const { mess } = useMess()
  const { go } = useNavigation()
  const { meal, bills, billRows } = data
  const collected = bills.payments.reduce((sum, p) => sum + p.amount, 0)
  const due = billRows.reduce((sum, r) => sum + r.due, 0)
  return (
    <>
      <PageHead title={`Hello, ${data.me.fullName.trim().split(/\s+/)[0]}`} subtitle={`${mess?.name} · ${monthLabel(data.year, data.month)}`}>
        <Shortcuts items={SHORTCUTS} />
      </PageHead>

      <Box sx={{ display: 'grid', gap: 2, mb: 2, gridTemplateColumns: { xs: 'minmax(0,1fr)', lg: 'repeat(2, minmax(0,1fr))' } }}>
        <AccountCard
          title="Meal Account"
          icon={<RestaurantIcon />}
          onOpen={() => go('meal-account')}
          main={{ label: 'Remaining balance', value: taka(meal.cashInHand), bad: meal.cashInHand < 0 }}
          facts={[
            ['Meal rate', money(meal.mealRate)],
            ['Expense', taka(meal.totalBazar)],
            ['Deposited', taka(meal.totalDeposits)],
          ]}
          progress={meal.totalDeposits > 0 ? (meal.totalBazar / meal.totalDeposits) * 100 : 0}
          progressText="of the meal deposits spent"
        />
        <AccountCard
          title="Rent & Bills"
          icon={<WalletIcon />}
          onOpen={() => go('rent-bills')}
          main={{ label: 'Outstanding', value: taka(due), bad: due > 0 }}
          facts={[
            ['Total bills', taka(bills.total)],
            ['Collected', taka(collected)],
            ['Members due', `${billRows.filter((r) => r.due > 0).length} of ${billRows.length}`],
          ]}
          progress={bills.total > 0 ? (collected / bills.total) * 100 : 0}
          progressText="of the bills collected"
        />
      </Box>

      <Box sx={{ display: 'grid', gap: 2, gridTemplateColumns: { xs: 'minmax(0,1fr)', lg: 'repeat(2, minmax(0,1fr))' }, alignItems: 'start' }}>
        <NeedsAttention />
        <RecentBazar title="Recent Bazar" entries={data.bazar.entries} />
      </Box>
    </>
  )
}
