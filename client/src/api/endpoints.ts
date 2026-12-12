// One function per API endpoint the UI uses.
import { api } from './client'
import type {
  Application, AuthResponse, BazarEntry, BazarMonth, BillCategory, BillMonth, Dashboard, DayMeals, DepositMonth,
  ItemCategory, ItemNameSuggestion, MealBoard, MeasureUnit, Member, MemberBillsRow, MessDetails, MessSettings, MessSummary, MyBills, MyDashboard, ProfileRequest,
} from './types'

const month = (year: number, m: number) => `year=${year}&month=${m}`

export const authApi = {
  login: (email: string, password: string) =>
    api<AuthResponse>('/auth/login', { method: 'POST', body: { email, password } }),
  register: (email: string, password: string) =>
    api<AuthResponse>('/auth/register', { method: 'POST', body: { email, password, phoneNumber: null } }),
}

export const profileApi = {
  get: () => api<ProfileRequest>('/profile'),
  submit: (profile: ProfileRequest) => api<ProfileRequest>('/profile', { method: 'POST', body: profile }),
}

export const messApi = {
  mine: () => api<MessSummary[]>('/messes/mine'),
  details: (messId: string) => api<MessDetails>(`/messes/${messId}`),
  create: (name: string) => api<MessDetails>('/messes', { method: 'POST', body: { name } }),
  updateSettings: (messId: string, settings: MessSettings) =>
    api<MessDetails>(`/messes/${messId}/settings`, { method: 'PUT', body: settings }),
  join: (joinCode: string) =>
    api('/messes/join', { method: 'POST', body: { joinCode, acceptedRulesVersion: null } }),
  members: (messId: string) => api<Member[]>(`/messes/${messId}/members`),
  applications: (messId: string) => api<Application[]>(`/messes/${messId}/applications`),
  approve: (messId: string, memberId: string) =>
    api(`/messes/${messId}/members/${memberId}/approve`, { method: 'POST', body: { note: null } }),
  activate: (messId: string, memberId: string) =>
    api(`/messes/${messId}/members/${memberId}/activate`, { method: 'POST' }),
  setRent: (messId: string, memberId: string, monthlyRent: number) =>
    api(`/messes/${messId}/members/${memberId}/rent`, { method: 'PUT', body: { monthlyRent } }),
}

export const dashboardApi = {
  get: (messId: string, year: number, m: number) => api<Dashboard>(`/messes/${messId}/dashboard?${month(year, m)}`),
  mine: (messId: string, year: number, m: number) => api<MyDashboard>(`/messes/${messId}/dashboard/me?${month(year, m)}`),
  closeMonth: (messId: string, year: number, m: number) =>
    api(`/messes/${messId}/settlement/close`, { method: 'POST', body: { year, month: m } }),
}

export const mealApi = {
  board: (messId: string, year: number, m: number) => api<MealBoard>(`/messes/${messId}/meals?${month(year, m)}`),
  set: (messId: string, body: { memberId: string | null; from: string; to: string; count: number }) =>
    api<DayMeals[]>(`/messes/${messId}/meals`, { method: 'PUT', body }),
  setDay: (messId: string, date: string, entries: { memberId: string; count: number }[]) =>
    api(`/messes/${messId}/meals/day`, { method: 'PUT', body: { date, entries } }),
}

export interface NewBazarLine {
  /** A catalog item, or null for a typed (custom) name. */
  itemId: string | null
  customItemName: string
  customCategory: ItemCategory
  quantity: number
  unit: MeasureUnit
  lineTotal: number
}

export const catalogApi = {
  itemNames: (messId: string) => api<ItemNameSuggestion[]>(`/messes/${messId}/catalog/item-names`),
}

export const bazarApi = {
  month: (messId: string, year: number, m: number) => api<BazarMonth>(`/messes/${messId}/bazar?${month(year, m)}`),
  create: (messId: string, date: string, note: string, lines: NewBazarLine[]) =>
    api<BazarEntry>(`/messes/${messId}/bazar`, {
      method: 'POST',
      body: {
        buyerMemberId: null,
        date,
        note: note || null,
        // A catalog item is sent by id (the server uses its name and category); otherwise the typed name.
        lines: lines.map((l) =>
          l.itemId
            ? { ...l, customItemName: null, customCategory: null, unitPrice: null }
            : { ...l, itemId: null, unitPrice: null }),
      },
    }),
  approve: (messId: string, entryId: string) => api(`/messes/${messId}/bazar/${entryId}/approve`, { method: 'POST' }),
  reject: (messId: string, entryId: string, note: string) =>
    api(`/messes/${messId}/bazar/${entryId}/reject`, { method: 'POST', body: { note } }),
}

export const depositApi = {
  month: (messId: string, year: number, m: number) => api<DepositMonth>(`/messes/${messId}/deposits?${month(year, m)}`),
  record: (messId: string, memberId: string, amount: number, date: string, note: string) =>
    api(`/messes/${messId}/deposits`, { method: 'POST', body: { memberId, amount, date, note: note || null } }),
  remove: (messId: string, depositId: string) => api(`/messes/${messId}/deposits/${depositId}`, { method: 'DELETE' }),
}

export const billApi = {
  month: (messId: string, year: number, m: number) => api<BillMonth>(`/messes/${messId}/bills?${month(year, m)}`),
  mine: (messId: string, year: number, m: number) => api<MyBills>(`/messes/${messId}/bills/mine?${month(year, m)}`),
  members: (messId: string, year: number, m: number) =>
    api<MemberBillsRow[]>(`/messes/${messId}/bills/members?${month(year, m)}`),
  record: (messId: string, category: BillCategory, amount: number, date: string, note: string) =>
    api(`/messes/${messId}/bills`, { method: 'POST', body: { category, amount, date, note: note || null } }),
  remove: (messId: string, billId: string) => api(`/messes/${messId}/bills/${billId}`, { method: 'DELETE' }),
}
