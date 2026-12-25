import { billKey, billLabel } from '../format'
import type { MonthData } from './data'

export type Report = 'members' | 'bazar' | 'bills'

type Cell = string | number

/** The rows of a report, headings first. */
export function monthRows(data: MonthData, report: Report): Cell[][] {
  if (report === 'members')
    return [
      ['Member', 'Meals', 'Meal deposit', 'Expense', 'Balance'],
      ...data.meal.members.map((m) => [m.fullName, m.meals, m.deposit, m.mealCost, m.balance]),
      ['Total', data.meal.totalMeals, data.meal.totalDeposits, data.meal.totalBazar, data.meal.cashInHand],
    ]
  if (report === 'bazar')
    return [
      ['Date', 'Buyer', 'Item', 'Quantity', 'Unit', 'Price', 'Status'],
      ...data.bazar.entries.flatMap((e) => e.lines.map((l) => [e.date, e.buyerName, l.itemName, l.quantity, l.unit, l.lineTotal, e.status])),
    ]
  const kinds = [...new Map(data.billRows.flatMap((r) => r.shares).map((s) => [billKey(s), billLabel(s.category, s.customName)]))]
  return [
    ['Member', ...kinds.map(([, label]) => label), 'Total', 'Paid', 'Due'],
    ...data.billRows.map((r) => [r.fullName, ...kinds.map(([key]) => r.shares.find((s) => billKey(s) === key)?.share ?? 0), r.total, r.paid, r.due]),
  ]
}

/** Quotes a cell. Text starting with = + - @ gets a ' so Excel shows it instead of running it as a formula. */
const cell = (value: Cell) => (typeof value === 'number' ? String(value) : `"${(/^[=+\-@]/.test(value) ? `'${value}` : value).replace(/"/g, '""')}"`)

export function downloadCsv(fileName: string, rows: Cell[][]) {
  // The BOM tells Excel the file is UTF-8, so Bangla names show correctly.
  const url = URL.createObjectURL(new Blob(['\ufeff', rows.map((r) => r.map(cell).join(',')).join('\r\n')], { type: 'text/csv' }))
  const link = document.createElement('a')
  link.href = url
  link.download = fileName
  link.click()
  URL.revokeObjectURL(url)
}
