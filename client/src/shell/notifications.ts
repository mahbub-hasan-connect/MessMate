import { createContext, useContext, useState } from 'react'
import { localDate, todayIso } from '../format'
import type { PageId } from './navigation'

export type NoticeKind = 'bazar' | 'profile' | 'rent' | 'balance' | 'joined' | 'done' | 'removed'

/** Something to tell the signed-in person. */
export interface NewsItem {
  key: string
  kind: NoticeKind
  title: string
  detail: string
  /** When it happened: a UTC time, or only a date (yyyy-MM-dd); null for something true right now, like rent that is due. */
  at: string | null
  page: PageId
  tab?: string
  /** They have to do something about it. */
  todo: boolean
  /** Their own change, never new to them. */
  mine?: boolean
}

export interface NotificationItem extends NewsItem {
  unread: boolean
}

export interface Notifications {
  items: NotificationItem[]
  unread: number
  markRead: (key: string) => void
  markAllRead: () => void
}

const isDate = (at: string) => at.length === 10
const toUtc = (at: string) => new Date(at.endsWith('Z') ? at : `${at}Z`)

export const shortList = (names: string[]) => (names.length <= 3 ? names.join(', ') : `${names.slice(0, 2).join(', ')} and ${names.length - 2} more`)

/** Adds read / unread to the news and sorts it: what needs doing first, then newest first. "Read" is remembered in this browser only. */
export function useReadState(news: NewsItem[], storageKey: string): Notifications {
  const [read, setRead] = useState<{ keys: string[]; until: string }>(() => {
    try {
      const saved = localStorage.getItem(storageKey)
      if (saved) return JSON.parse(saved)
    } catch {
      // Unreadable value: start again below.
    }
    // First visit: older history counts as read, so the bell does not start at 50.
    const first = { keys: [], until: new Date().toISOString() }
    localStorage.setItem(storageKey, JSON.stringify(first))
    return first
  })
  const save = (next: typeof read) => {
    setRead(next)
    localStorage.setItem(storageKey, JSON.stringify(next))
  }
  // Something with only a date is old when its day is before the day everything was last read.
  const isOld = (at: string) => (isDate(at) ? at < localDate(read.until) : toUtc(at).toISOString() <= read.until)

  const items = news
    .map((item) => ({ ...item, unread: !item.mine && !read.keys.includes(item.key) && (item.todo || item.at === null || !isOld(item.at)) }))
    .sort((a, b) => Number(b.todo) - Number(a.todo) || (a.todo ? 0 : (b.at ?? '').localeCompare(a.at ?? '')))

  return {
    items,
    unread: items.filter((i) => i.unread).length,
    markRead: (key) => save({ ...read, keys: [...new Set([...read.keys, key])].slice(-200) }),
    markAllRead: () => save({ keys: items.map((i) => i.key).slice(0, 200), until: new Date().toISOString() }),
  }
}

export const NotificationsContext = createContext<Notifications | null>(null)

/** The one shared list, so the bell, the sidebar and the page always agree. */
export function useNotifications() {
  const context = useContext(NotificationsContext)
  if (!context) throw new Error('useNotifications must be used inside the app layout.')
  return context
}

/** "Today, 01:30 PM", "Yesterday, 08:45 PM", "18 Dec, 07:20 PM", only the day for a date, or "Now". */
export function whenLabel(at: string | null) {
  if (at === null) return 'Now'
  const day = isDate(at) ? at : localDate(at)
  const date = isDate(at) ? new Date(`${at}T00:00:00`) : toUtc(at)
  const yesterday = new Date()
  yesterday.setDate(yesterday.getDate() - 1)
  const name =
    day === todayIso() ? 'Today' : day === localDate(yesterday.toISOString()) ? 'Yesterday' : date.toLocaleDateString('en-GB', { day: 'numeric', month: 'short' })
  return isDate(at) ? name : `${name}, ${date.toLocaleTimeString('en-US', { hour: '2-digit', minute: '2-digit' })}`
}
