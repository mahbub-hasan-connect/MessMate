import { money, monthLabel, todayIso } from '../format'
import type { NewsItem } from '../shell/notifications'
import { useMess } from '../useMess'
import { useMember } from './data'

/**
 * A member's news: what they owe, their bazar and profile requests, money received from them. A co-host
 * also gets the bazar they may approve. Nothing about other members' rent or profile.
 */
export function useMemberNews(): NewsItem[] {
  const { data } = useMember()
  const { mess, isCoHost } = useMess()
  const items: NewsItem[] = []
  if (!mess) return items
  const myId = mess.myMemberId
  const monthKey = `${data.year}-${String(data.month).padStart(2, '0')}`

  if (isCoHost)
    for (const e of data.bazar.entries)
      if (e.status === 'Pending' && e.buyerMemberId !== myId)
        items.push({ key: `bazar-${e.entryId}`, kind: 'bazar', title: `Bazar by ${e.buyerName}: ${money(e.total)}`, detail: `${e.date} · waiting for your approval`, at: null, page: 'bazar', tab: 'Pending', todo: true })

  // From the mess's rent reminder day of the selected month (at once for a past month).
  const reminderDay = `${monthKey}-${String(mess.rentNoticeDay).padStart(2, '0')}`
  if (data.bills.due > 0 && todayIso() >= reminderDay)
    items.push({ key: `rent-${monthKey}-${data.bills.due}`, kind: 'rent', title: `Your rent & bills due: ${money(data.bills.due)}`, detail: `${monthLabel(data.year, data.month)} · give it to your manager`, at: null, page: 'rent-bills', todo: true })

  const livedHere = data.meal.members.some((m) => m.memberId === myId)
  if (livedHere && data.mine.mealBalance < mess.lowBalanceThreshold)
    items.push({ key: `balance-${monthKey}-${data.mine.deposit}`, kind: 'balance', title: `Your meal balance is low: ${money(data.mine.mealBalance)}`, detail: 'Give a meal deposit to your manager', at: null, page: 'meal-account', todo: true })

  if (data.profile.pendingChange)
    items.push({ key: `profile-${data.profile.pendingChange.requestId}`, kind: 'profile', title: 'Your profile change', detail: 'Waiting for the manager’s approval', at: data.profile.pendingChange.requestedAtUtc, page: 'my-profile', todo: false, mine: true })

  for (const e of data.bazar.entries) {
    if (e.buyerMemberId !== myId) continue
    const text = `${e.lines.map((l) => l.itemName).join(', ')} · ${money(e.total)}`
    if (e.status === 'Rejected') items.push({ key: `rejected-${e.entryId}`, kind: 'removed', title: 'Your bazar was rejected', detail: e.decisionNote ? `${text} · ${e.decisionNote}` : text, at: e.date, page: 'bazar', todo: false })
    else if (e.status === 'Approved') items.push({ key: `approved-${e.entryId}`, kind: 'done', title: 'Your bazar was approved', detail: text, at: e.date, page: 'bazar', todo: false })
    else items.push({ key: `waiting-${e.entryId}`, kind: 'bazar', title: 'Your bazar is waiting', detail: `${text} · not approved yet`, at: e.date, page: 'bazar', todo: false, mine: true })
  }
  for (const d of data.deposits.deposits)
    if (d.memberId === myId) items.push({ key: `deposit-${d.depositId}`, kind: 'done', title: `Meal deposit received: ${money(d.amount)}`, detail: d.note ?? 'Added to your meal account', at: d.date, page: 'meal-account', todo: false })
  for (const p of data.bills.payments)
    items.push({ key: `payment-${p.paymentId}`, kind: 'done', title: `Rent & bills payment received: ${money(p.amount)}`, detail: p.note ?? 'Added to your rent & bills account', at: p.date, page: 'rent-bills', todo: false })
  return items
}
