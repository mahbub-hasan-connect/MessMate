// TypeScript shapes of the API responses. They mirror the C# records in MessMate.Application.

export type MemberRole = 'Member' | 'Manager'
export type MembershipStatus = 'Pending' | 'Approved' | 'Rejected' | 'Active' | 'Left'
export type MonthStatus = 'Open' | 'Closed'
export type BazarStatus = 'Pending' | 'Approved' | 'Rejected'
export type ItemCategory = 'Vegetables' | 'FishAndMeat' | 'Spices' | 'Grocery' | 'Snacks' | 'Others'
export type MeasureUnit = 'Kg' | 'Gram' | 'Litre' | 'Millilitre' | 'Piece' | 'Dozen'

export const ITEM_CATEGORIES: ItemCategory[] = ['Vegetables', 'FishAndMeat', 'Spices', 'Grocery', 'Snacks', 'Others']
export const MEASURE_UNITS: MeasureUnit[] = ['Kg', 'Gram', 'Litre', 'Millilitre', 'Piece', 'Dozen']

export interface AuthResponse {
  token: string
  expiresAtUtc: string
}

export type SignUpMode = 'CreateMess' | 'JoinMess' | 'RequestMess'

export interface SignUpResponse {
  token: string
  expiresAtUtc: string
  /** null while a join request waits for the manager. */
  messId: string | null
}

export interface ProfileRequest {
  fullName: string
  phone: string
  homeAddress: string
  guardianName: string
  guardianPhone: string
  emergencyContactName: string
  emergencyContactPhone: string
  institution: string | null
}

export interface Profile extends ProfileRequest {
  userId: string
}

export interface MessSummary {
  messId: string
  name: string
  myRole: MemberRole
  myStatus: MembershipStatus
}

export interface Rules {
  version: number
  content: string
  effectiveFromUtc: string
}

export interface MessDetails {
  messId: string
  name: string
  joinCode: string | null
  acceptsJoinRequests: boolean
  mealCutoffTime: string
  rentNoticeDay: number
  lowBalanceThreshold: number
  autoMealsPerDay: number
  currentRules: Rules | null
  hasAcceptedCurrentRules: boolean
  myRole: MemberRole
  isCoHost: boolean
  myMemberId: string
}

/** What an outsider sees of a mess before joining: never its members or accounts. */
export interface JoinPreview {
  messId: string
  name: string
  managerName: string
  currentRules: Rules | null
}

export interface MessSettings {
  mealCutoffTime: string
  rentNoticeDay: number
  lowBalanceThreshold: number
  autoMealsPerDay: number
}

export interface Member {
  memberId: string
  fullName: string
  role: MemberRole
  isCoHost: boolean
  roomNumber: string | null
  joinedAtUtc: string | null
}

/** Everything a member registered with (Manager only). */
export interface MemberDetails {
  memberId: string
  role: MemberRole
  isCoHost: boolean
  status: MembershipStatus
  joinedAtUtc: string | null
  leftAtUtc: string | null
  acceptedRulesVersion: number | null
  profile: Profile | null
}

export type ProfileChangeStatus = 'Pending' | 'Approved' | 'Rejected'

export interface ProfileChange {
  requestId: string
  memberId: string
  status: ProfileChangeStatus
  requestedAtUtc: string
  current: Profile | null
  requested: Profile
}

export interface MyProfile {
  profile: Profile | null
  pendingChange: ProfileChange | null
}

export interface ProfileChangeResult {
  applied: boolean
  profile: Profile | null
  pendingChange: ProfileChange | null
}

export interface DayMeals {
  date: string
  count: number
  /** True when someone entered the count; false when it is the mess's auto count. */
  isCustom: boolean
}

export interface MealBoard {
  year: number
  month: number
  status: MonthStatus
  totalMeals: number
  mealsToDate: number
  members: { memberId: string; fullName: string; totalMeals: number; mealsToDate: number; days: DayMeals[] }[]
}

/** A name to suggest while typing a bazar item: a catalog item (itemId) or a name used before. */
export interface ItemNameSuggestion {
  name: string
  category: ItemCategory
  unit: MeasureUnit
  itemId: string | null
}

export interface BazarLine {
  itemName: string
  category: ItemCategory
  quantity: number
  unit: MeasureUnit
  unitPrice: number
  lineTotal: number
}

export interface BazarEntry {
  entryId: string
  buyerMemberId: string
  buyerName: string
  date: string
  status: BazarStatus
  total: number
  note: string | null
  decisionNote: string | null
  lines: BazarLine[]
}

export interface BazarMonth {
  approvedTotal: number
  pendingTotal: number
  entries: BazarEntry[]
}

export interface Deposit {
  depositId: string
  memberId: string
  memberName: string
  amount: number
  date: string
  note: string | null
}

export interface MemberDepositTotal {
  memberId: string
  memberName: string
  total: number
  count: number
  lastDate: string | null
}

export interface DepositMonth {
  total: number
  deposits: Deposit[]
  byMember: MemberDepositTotal[]
}

export type BillCategory = 'Rent' | 'Electricity' | 'Gas' | 'Water' | 'Internet' | 'Cook' | 'EidBonus' | 'Miscellaneous' | 'Custom'

/** 'Custom' is a bill the manager names (Cleaning, Security...); it comes last in the Add bill list. */
export const BILL_CATEGORIES: BillCategory[] = ['Rent', 'Electricity', 'Gas', 'Water', 'Internet', 'Cook', 'EidBonus', 'Miscellaneous', 'Custom']

export interface BillShare {
  memberId: string
  fullName: string
  amount: number
}

export interface Bill {
  billId: string
  category: BillCategory
  amount: number
  date: string
  note: string | null
  isCustomSplit: boolean
  fixedShares: BillShare[]
  /** The name of a Custom bill, e.g. "Cleaning"; null for the other kinds. */
  customName: string | null
}

export interface BillMonth {
  year: number
  month: number
  total: number
  categories: { category: BillCategory; total: number; customName: string | null }[]
  bills: Bill[]
  payments: BillPayment[]
}

export type BillPaymentStatus = 'NoBills' | 'Due' | 'PartlyPaid' | 'Paid'

export interface MemberBillShare {
  category: BillCategory
  share: number
  isCustom: boolean
  customName: string | null
}

export interface BillPayment {
  paymentId: string
  memberId: string
  fullName: string
  amount: number
  date: string
  note: string | null
}

export interface MemberBillsRow {
  memberId: string
  fullName: string
  shares: MemberBillShare[]
  total: number
  paid: number
  due: number
  status: BillPaymentStatus
}

export interface MyBills {
  year: number
  month: number
  lines: MemberBillShare[]
  total: number
  paid: number
  due: number
  status: BillPaymentStatus
  payments: BillPayment[]
}

/** One line of the mess's change history (Manager only). */
export interface AuditEntry {
  atUtc: string
  userId: string
  userName: string
  entityName: string
  action: string
  oldValue: string | null
  newValue: string | null
}

export interface MemberSettlementRow {
  memberId: string
  fullName: string
  meals: number
  mealCost: number
  deposit: number
  balance: number
}

export interface MyDashboard {
  messName: string
  year: number
  month: number
  status: MonthStatus
  role: MemberRole
  mealRate: number
  meals: number
  mealCost: number
  deposit: number
  mealBalance: number
  rent: number
  billShares: number
  otherBills: number
  billsPaid: number
  billsDue: number
  billsStatus: BillPaymentStatus
  netBalance: number
  myMealsToday: number | null
}

/** The mess overview (general dashboard): the shared meal account only, visible to every member. */
export interface Dashboard {
  messName: string
  year: number
  month: number
  status: MonthStatus
  mealRate: number
  totalBazar: number
  pendingBazarCount: number
  totalMeals: number
  totalDeposits: number
  cashInHand: number
  mealsToday: number | null
  bazarByCategory: { category: ItemCategory; amount: number }[]
  bazarByItem: { name: string; amount: number }[]
  dailyBazar: { date: string; amount: number }[]
  members: MemberSettlementRow[]
}

export const DOCUMENT_KINDS = ['Nid', 'BirthCertificate', 'JobIdCard', 'StudentIdCard'] as const
export type DocumentKind = (typeof DOCUMENT_KINDS)[number]

/** An uploaded identity document, without the file itself. */
export interface MemberDocument {
  kind: DocumentKind
  fileName: string
  contentType: string
  sizeBytes: number
  uploadedAtUtc: string
}

/** Someone asking to join, as the manager sees it. */
export interface JoinRequest {
  requestId: string
  requestedAtUtc: string
  note: string | null
  email: string
  profile: Profile
}

/** My own join request. */
export interface MyJoinRequest {
  requestId: string
  messName: string
  managerName: string
  status: 'Pending' | 'Rejected'
  requestedAtUtc: string
}
