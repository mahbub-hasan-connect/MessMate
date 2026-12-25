// One function per API endpoint the UI uses.
import { api, apiBlob, apiUpload } from './client'
import type {
  AuditEntry, AuthResponse, BazarEntry, BazarMonth, Bill, BillCategory, BillMonth, BillPayment, Dashboard, DayMeals, DepositMonth,
  DocumentKind, ItemCategory, ItemNameSuggestion, JoinPreview, MealBoard, MeasureUnit, JoinRequest, MyJoinRequest, Member, MemberBillsRow, MemberDetails, MemberDocument, MessDetails,
  MessSettings, MessSummary, MyBills, MyDashboard, MyProfile, Profile, ProfileChange, ProfileChangeResult, ProfileRequest,
  Rules, SignUpMode, SignUpResponse,
} from './types'

const month = (year: number, m: number) => `year=${year}&month=${m}`

export const authApi = {
  login: (email: string, password: string) =>
    api<AuthResponse>('/auth/login', { method: 'POST', body: { email, password } }),
  /** One step: account + profile + create a mess (or join one with its code and accept its rules). */
  signUp: (body: {
    email: string
    password: string
    profile: ProfileRequest
    mode: SignUpMode
    messName: string | null
    joinCode: string | null
    acceptedRulesVersion: number | null
    requestMessId: string | null
    requestNote: string | null
  }) => api<SignUpResponse>('/auth/signup', { method: 'POST', body }),
}

export const profileApi = {
  get: () => api<Profile>('/profile'),
  submit: (profile: ProfileRequest) => api<Profile>('/profile', { method: 'POST', body: profile }),
  /** My profile in a mess, with my change request waiting for the Manager. */
  mine: (messId: string) => api<MyProfile>(`/messes/${messId}/my-profile`),
  requestChange: (messId: string, profile: ProfileRequest) =>
    api<ProfileChangeResult>(`/messes/${messId}/my-profile`, { method: 'PUT', body: profile }),
  pendingChanges: (messId: string) => api<ProfileChange[]>(`/messes/${messId}/profile-changes`),
  decide: (messId: string, requestId: string, approve: boolean) =>
    api<ProfileChange>(`/messes/${messId}/profile-changes/${requestId}/${approve ? 'approve' : 'reject'}`, { method: 'POST' }),
}

export const messApi = {
  mine: () => api<MessSummary[]>('/messes/mine'),
  details: (messId: string) => api<MessDetails>(`/messes/${messId}`),
  create: (name: string) => api<MessDetails>('/messes', { method: 'POST', body: { name } }),
  updateSettings: (messId: string, settings: MessSettings) =>
    api<MessDetails>(`/messes/${messId}/settings`, { method: 'PUT', body: settings }),
  preview: (joinCode: string) => api<JoinPreview>(`/messes/join/${encodeURIComponent(joinCode)}`),
  join: (joinCode: string, acceptedRulesVersion: number | null) =>
    api('/messes/join', { method: 'POST', body: { joinCode, acceptedRulesVersion } }),
  /** Messes whose manager has exactly this phone number or email. */
  findByManager: (contact: string) => api<JoinPreview[]>('/messes/find-by-manager', { method: 'POST', body: { contact } }),
  requestToJoin: (messId: string, note: string | null, acceptedRulesVersion: number | null) =>
    api<MyJoinRequest>('/messes/join-requests', { method: 'POST', body: { messId, note, acceptedRulesVersion } }),
  myRequest: () => api<MyJoinRequest | null>('/messes/join-requests/mine'),
  cancelMyRequest: () => api('/messes/join-requests/mine', { method: 'DELETE' }),
  joinRequests: (messId: string) => api<JoinRequest[]>(`/messes/${messId}/join-requests`),
  decideJoinRequest: (messId: string, requestId: string, approve: boolean) =>
    api(`/messes/${messId}/join-requests/${requestId}/${approve ? 'approve' : 'reject'}`, { method: 'POST' }),
  allowJoinRequests: (messId: string, allow: boolean) =>
    api<MessDetails>(`/messes/${messId}/join-requests/allowed`, { method: 'PUT', body: { allow } }),
  acceptRules: (messId: string) => api<MessDetails>(`/messes/${messId}/rules/accept`, { method: 'POST' }),
  publishRules: (messId: string, content: string) => api<Rules>(`/messes/${messId}/rules`, { method: 'POST', body: { content } }),
  regenerateJoinCode: (messId: string) => api<MessDetails>(`/messes/${messId}/join-code`, { method: 'POST' }),
  members: (messId: string) => api<Member[]>(`/messes/${messId}/members`),
  memberDetails: (messId: string, memberId: string) => api<MemberDetails>(`/messes/${messId}/members/${memberId}`),
  setCoHost: (messId: string, memberId: string, isCoHost: boolean) =>
    api<Member>(`/messes/${messId}/members/${memberId}/co-host`, { method: 'PUT', body: { isCoHost } }),
  remove: (messId: string, memberId: string) => api(`/messes/${messId}/members/${memberId}/remove`, { method: 'POST' }),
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
  /** buyerMemberId null = the signed-in member bought it. */
  create: (messId: string, date: string, note: string, lines: NewBazarLine[], buyerMemberId: string | null = null) =>
    api<BazarEntry>(`/messes/${messId}/bazar`, {
      method: 'POST',
      body: {
        buyerMemberId,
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
  record: (
    messId: string,
    body: {
      category: BillCategory
      amount: number
      date: string
      note: string | null
      fixedShares: { memberId: string; amount: number }[] | null
      customName: string | null
    },
  ) => api<Bill>(`/messes/${messId}/bills`, { method: 'POST', body }),
  remove: (messId: string, billId: string) => api(`/messes/${messId}/bills/${billId}`, { method: 'DELETE' }),
  copyPrevious: (messId: string, year: number, m: number) =>
    api<Bill[]>(`/messes/${messId}/bills/copy-previous`, { method: 'POST', body: { year, month: m } }),
  /** amount null = pay everything still due this month. */
  pay: (messId: string, body: { memberId: string; year: number; month: number; amount: number | null; date: string; note: string | null }) =>
    api<BillPayment>(`/messes/${messId}/bills/payments`, { method: 'POST', body }),
  removePayment: (messId: string, paymentId: string) => api(`/messes/${messId}/bills/payments/${paymentId}`, { method: 'DELETE' }),
}

export const auditApi = {
  recent: (messId: string, take = 50) => api<AuditEntry[]>(`/messes/${messId}/audit?take=${take}`),
}

/** Optional identity documents: JPG, PNG or PDF, at most 5 MB each. */
export const documentApi = {
  mine: () => api<MemberDocument[]>('/profile/documents'),
  upload: (kind: DocumentKind, file: File) => apiUpload<MemberDocument>(`/profile/documents/${kind}`, file),
  remove: (kind: DocumentKind) => api<void>(`/profile/documents/${kind}`, { method: 'DELETE' }),
  myFile: (kind: DocumentKind) => apiBlob(`/profile/documents/${kind}/file`),
  /** A member's documents (manager only). */
  ofMember: (messId: string, memberId: string) => api<MemberDocument[]>(`/messes/${messId}/members/${memberId}/documents`),
  memberFile: (messId: string, memberId: string, kind: DocumentKind) =>
    apiBlob(`/messes/${messId}/members/${memberId}/documents/${kind}/file`),
}
