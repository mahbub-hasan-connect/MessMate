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

export interface MessSummary {
  messId: string
  name: string
  myRole: MemberRole
  myStatus: MembershipStatus
}

export interface MessDetails {
  messId: string
  name: string
  joinCode: string | null
  mealCutoffTime: string
  rentNoticeDay: number
  lowBalanceThreshold: number
  autoMealsPerDay: number
  myRole: MemberRole
  myMemberId: string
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
  roomNumber: string | null
  joinedAtUtc: string | null
}

export interface Application {
  memberId: string
  userId: string
  status: MembershipStatus
  appliedAtUtc: string
  profile: { fullName: string; phone: string; institution: string | null } | null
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

export interface DepositMonth {
  total: number
  deposits: Deposit[]
}

export type BillCategory = 'Electricity' | 'Gas' | 'Water' | 'Internet' | 'Cook' | 'EidBonus' | 'Miscellaneous'

export const BILL_CATEGORIES: BillCategory[] = ['Electricity', 'Gas', 'Water', 'Internet', 'Cook', 'EidBonus', 'Miscellaneous']

export interface Bill {
  billId: string
  category: BillCategory
  amount: number
  date: string
  note: string | null
}

export interface BillMonth {
  year: number
  month: number
  total: number
  bills: Bill[]
}

export interface MyBills {
  year: number
  month: number
  residentCount: number
  rent: number
  lines: { category: BillCategory; total: number; myShare: number }[]
  otherBillsTotal: number
}

export interface MemberBillsRow {
  memberId: string
  fullName: string
  rent: number
  shares: { category: BillCategory; share: number }[]
  total: number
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
  netBalance: number
  myMealsToday: number | null
}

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
  me: { memberId: string; role: MemberRole; meals: number; mealCost: number; deposit: number; balance: number; monthlyRent: number }
  bazarByCategory: { category: ItemCategory; amount: number }[]
  dailyBazar: { date: string; amount: number }[]
  members: MemberSettlementRow[]
}
