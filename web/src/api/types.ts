// The API's shapes, as documented in documentation/API.md. Every instant is UTC (ISO 8601 with Z).

export type Role = 'Employee' | 'CompanyAdmin'

export interface LoginResponse {
  accessToken: string
  tokenType: string
  expiresAtUtc: string
}

export interface Me {
  employeeId: number
  email: string
  fullName: string
  role: Role
  companyId: number
  companyName: string
  timeZone: string
}

// RFC 9457 problem details, as the API returns them.
export interface ProblemDetails {
  type?: string
  title?: string
  status?: number
  detail?: string
  errors?: Record<string, string[]>
  [key: string]: unknown
}

export interface Shift {
  id: number
  clockInUtc: string
  clockInSource: string
  clockOutUtc: string | null
  clockOutSource: string | null
  durationSeconds: number | null
  isOverdue: boolean
}

export interface ClockState {
  isClockedIn: boolean
  shift: Shift | null
  timeZone: string
}

export interface Page<T> {
  items: T[]
  page: number
  pageSize: number
  totalCount: number
  timeZone: string
}

// Admin (D-062, D-068, D-069)

export interface AdminShift {
  employeeId: number
  employeeName: string
  shift: Shift
}

export interface OverdueShifts {
  items: AdminShift[]
  timeZone: string
}

export interface EmployeeSummary {
  id: number
  email: string
  fullName: string
  role: Role
  isActive: boolean
  hasPassword: boolean
}

export interface NewEmployee {
  email: string
  fullName: string
  role: Role
  password: string
}

export interface EmployeeMonth {
  employeeId: number
  employeeName: string
  isActive: boolean
  month: string
  months: string[]
  shifts: Shift[]
  totalSeconds: number
  openShifts: number
  timeZone: string
}
