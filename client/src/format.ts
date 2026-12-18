// Display helpers.

export const money = (value: number) =>
  `${value < 0 ? '-' : ''}৳${Math.abs(value).toLocaleString('en-US', { minimumFractionDigits: 2, maximumFractionDigits: 2 })}`

/** Today's date as yyyy-MM-dd in the browser's local time zone. */
export const todayIso = () => {
  const now = new Date()
  const pad = (n: number) => String(n).padStart(2, '0')
  return `${now.getFullYear()}-${pad(now.getMonth() + 1)}-${pad(now.getDate())}`
}

export const monthLabel = (year: number, month: number) =>
  new Date(year, month - 1, 1).toLocaleString('en-US', { month: 'long', year: 'numeric' })

export const categoryLabel = (category: string) => (category === 'FishAndMeat' ? 'Fish & Meat' : category)

const BILL_LABELS: Record<string, string> = { Rent: 'Flat rent', Cook: 'Cook (bua)', EidBonus: 'Eid bonus' }

const BILL_LABELS_EXTRA: Record<string, string> = { Custom: 'Other (type a name)' }

/** A bill's display name: a Custom bill shows its own name (Cleaning, Security...). */
export const billLabel = (category: string, customName?: string | null) =>
  customName ?? BILL_LABELS[category] ?? BILL_LABELS_EXTRA[category] ?? category

/** One column / row per kind of bill: the category, or the name of a Custom bill (ignoring case). */
export const billKey = (bill: { category: string; customName?: string | null }) =>
  bill.customName ? `Custom:${bill.customName.toUpperCase()}` : bill.category

/** A UTC timestamp from the API shown as the local calendar date (yyyy-MM-dd). */
export const localDate = (utc: string | null | undefined) => {
  if (!utc) return '—'
  const d = new Date(utc.endsWith('Z') ? utc : `${utc}Z`)
  const pad = (n: number) => String(n).padStart(2, '0')
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}`
}
