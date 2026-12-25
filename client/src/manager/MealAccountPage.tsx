import { Button, Tab, Tabs } from '@mui/material'
import { useState } from 'react'
import { dashboardApi } from '../api/endpoints'
import { useApp } from '../auth/AppContext'
import { monthLabel } from '../format'
import { DepositsPage } from '../pages/DepositsPage'
import { MealsPage } from '../pages/MealsPage'
import { MyMealAccountSection } from '../sections/MyMealAccountSection'
import { MealOverview } from '../shell/MealOverview'
import { useNavigation } from '../shell/navigation'
import { RecentBazar } from '../shell/RecentBazar'
import { AskDialog, PageHead, type Question } from '../shell/ui'
import { useManager } from './data'

const TABS = [
  { id: 'overview', label: 'Overview' },
  { id: 'meals', label: 'Daily meals' },
  { id: 'deposits', label: 'Meal deposits' },
  { id: 'mine', label: 'My meal account' },
]

/** The meal account: spending, members' balances, daily meals and meal deposits. No rent or bills here. */
export function MealAccountPage() {
  const { place } = useNavigation()
  const { year, month } = useApp()
  const [tab, setTab] = useState(place.tab ?? 'overview')
  return (
    <>
      <PageHead title="Meal Account" subtitle="Track meal expenses and balance effortlessly." />
      <Tabs value={tab} onChange={(_, v) => setTab(v)} variant="scrollable" allowScrollButtonsMobile sx={{ mb: 2.5, borderBottom: 1, borderColor: 'divider' }}>
        {TABS.map((t) => (
          <Tab key={t.id} value={t.id} label={t.label} />
        ))}
      </Tabs>
      {tab === 'overview' && <Overview onDeposits={() => setTab('deposits')} />}
      {tab === 'meals' && <MealsPage key={`${year}-${month}`} />}
      {tab === 'deposits' && <DepositsPage key={`${year}-${month}`} />}
      {tab === 'mine' && <MyMealAccountSection />}
    </>
  )
}

function Overview({ onDeposits }: { onDeposits: () => void }) {
  const { messId } = useApp()
  const { data, act } = useManager()
  const { go } = useNavigation()
  const [question, setQuestion] = useState<Question | null>(null)
  const { meal, lastMeal } = data

  const closeMonth = () =>
    setQuestion({
      title: `Close ${monthLabel(meal.year, meal.month)}?`,
      text: 'The meal rate and balances become final. Meals, bazar, deposits and bills of this month can no longer be changed.',
      button: 'Close month',
      onYes: () => void act(() => dashboardApi.closeMonth(messId!, meal.year, meal.month), 'Month closed.'),
    })

  return (
    <>
      <MealOverview
        meal={meal}
        lastMeal={lastMeal}
        onExpense={() => go('bazar')}
        onMembers={() => go('members')}
        onDeposits={onDeposits}
        action={
          meal.status === 'Open' && (
            <Button variant="outlined" size="small" onClick={closeMonth}>
              Close month
            </Button>
          )
        }
      >
        <RecentBazar title="Recent Meal Activity" entries={data.bazar.entries} />
      </MealOverview>
      <AskDialog question={question} onClose={() => setQuestion(null)} />
    </>
  )
}
