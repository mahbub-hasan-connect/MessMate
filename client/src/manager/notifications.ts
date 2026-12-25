import type { AuditEntry } from '../api/types'
import { localDate, money, monthLabel, todayIso } from '../format'
import type { PageId } from '../shell/navigation'
import { shortList, type NewsItem, type NoticeKind } from '../shell/notifications'
import { useMess } from '../useMess'
import { useManager } from './data'

const NEW_MEMBER_DAYS = 7

/** The day from which someone counts as a new member. */
function newSince() {
  const day = new Date()
  day.setDate(day.getDate() - NEW_MEMBER_DAYS)
  return localDate(day.toISOString())
}

/** What each kind of change in the mess's history is called, and the page it belongs to. */
const ACTIVITY: Record<string, { title: string; page: PageId; tab?: string; kind?: NoticeKind }> = {
  BazarCreated: { title: 'Bazar added', page: 'bazar', kind: 'bazar' },
  BazarUpdated: { title: 'Bazar changed', page: 'bazar', kind: 'bazar' },
  BazarDeleted: { title: 'Bazar deleted', page: 'bazar', kind: 'removed' },
  BazarApproved: { title: 'Bazar approved', page: 'bazar' },
  BazarRejected: { title: 'Bazar rejected', page: 'bazar', kind: 'removed' },
  DepositRecorded: { title: 'Meal deposit received', page: 'meal-account', tab: 'deposits' },
  DepositDeleted: { title: 'Meal deposit removed', page: 'meal-account', tab: 'deposits', kind: 'removed' },
  BillRecorded: { title: 'Bill added', page: 'rent-bills', kind: 'rent' },
  BillDeleted: { title: 'Bill deleted', page: 'rent-bills', kind: 'removed' },
  BillPaymentRecorded: { title: 'Rent & bills payment received', page: 'rent-bills', tab: 'deposits' },
  BillPaymentDeleted: { title: 'Rent & bills payment removed', page: 'rent-bills', tab: 'deposits', kind: 'removed' },
  MealsChanged: { title: 'Meals changed', page: 'meal-account', tab: 'meals' },
  MonthClosed: { title: 'Month closed', page: 'meal-account' },
}

const describe = (entry: AuditEntry) => `${entry.newValue ?? entry.oldValue ?? ''} · by ${entry.userName}`.replace(/^ · /, '')

/** The manager's news: first what needs doing (approvals, unpaid rent, low meal balance), then who joined and what changed. */
export function useManagerNews(): NewsItem[] {
  const { data } = useManager()
  const { mess } = useMess()
  const items: NewsItem[] = []
  const nameOf = (id: string) => data.members.find((m) => m.memberId === id)?.fullName ?? 'A member'

  for (const r of data.requests)
    items.push({ key: `join-${r.requestId}`, kind: 'joined', title: `${r.profile.fullName} wants to join`, detail: 'Waiting for your approval', at: r.requestedAtUtc, page: 'members', todo: true })
  for (const c of data.changes)
    items.push({ key: `profile-${c.requestId}`, kind: 'profile', title: `${nameOf(c.memberId)} changed their profile`, detail: 'Waiting for your approval', at: c.requestedAtUtc, page: 'members', todo: true })
  for (const e of data.bazar.entries)
    if (e.status === 'Pending')
      items.push({ key: `bazar-${e.entryId}`, kind: 'bazar', title: `Bazar by ${e.buyerName}: ${money(e.total)}`, detail: `${e.date} · waiting for your approval`, at: null, page: 'bazar', tab: 'Pending', todo: true })

  // Rent & bills: from the mess's rent reminder day of the selected month (at once for a past month).
  const reminderDay = `${data.year}-${String(data.month).padStart(2, '0')}-${String(mess?.rentNoticeDay ?? 1).padStart(2, '0')}`
  const owing = todayIso() >= reminderDay ? data.billRows.filter((r) => r.due > 0) : []
  if (owing.length > 0) {
    const due = owing.reduce((sum, r) => sum + r.due, 0)
    items.push({ key: `rent-${reminderDay}-${due}`, kind: 'rent', title: `Rent & bills due: ${money(due)}`, detail: `${monthLabel(data.year, data.month)} · ${shortList(owing.map((r) => r.fullName))}`, at: null, page: 'rent-bills', tab: 'due', todo: true })
  }

  // Meal account: members whose balance is below the mess's limit (0 = only those who owe money).
  const low = data.meal.members.filter((m) => m.balance < (mess?.lowBalanceThreshold ?? 0))
  if (low.length > 0)
    items.push({ key: `balance-${reminderDay}-${low.map((m) => m.memberId).join()}`, kind: 'balance', title: `Low meal balance: ${low.length} ${low.length === 1 ? 'member' : 'members'}`, detail: shortList(low.map((m) => `${m.fullName} (${money(m.balance)})`)), at: null, page: 'meal-account', tab: 'deposits', todo: true })

  for (const m of data.members)
    if (m.role !== 'Manager' && m.joinedAtUtc && localDate(m.joinedAtUtc) >= newSince())
      items.push({ key: `joined-${m.memberId}`, kind: 'joined', title: 'New member joined', detail: `${m.fullName} has joined the mess.`, at: m.joinedAtUtc, page: 'members', todo: false })

  data.activity.forEach((a, i) => {
    const known = ACTIVITY[a.action]
    if (known) items.push({ key: `activity-${a.atUtc}-${a.action}-${i}`, kind: known.kind ?? 'done', title: known.title, detail: describe(a), at: a.atUtc, page: known.page, tab: known.tab, todo: false, mine: a.userId === data.me.userId })
  })

  return items
}
