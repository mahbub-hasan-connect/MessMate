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

const BILL_LABELS: Record<string, string> = { Cook: 'Cook (bua)', EidBonus: 'Eid bonus' }

export const billLabel = (category: string) => BILL_LABELS[category] ?? category
