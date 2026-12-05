import type {
  ClockState,
  EmployeeMonth,
  EmployeeSummary,
  LoginResponse,
  Me,
  NewEmployee,
  OverdueShifts,
  Page,
  ProblemDetails,
  Shift,
} from './types'

// A failed request. `status` is 0 when the API couldn't be reached at all.
export class ApiError extends Error {
  readonly status: number
  readonly problem: ProblemDetails | null

  constructor(status: number, problem: ProblemDetails | null, message: string) {
    super(message)
    this.name = 'ApiError'
    this.status = status
    this.problem = problem
  }
}

export type SessionEndReason = 'expired' | 'deactivated'

// The title the API gives a deactivated caller's 403 (D-052); a role's 403 is titled "Forbidden".
export const deactivatedTitle = 'Employee deactivated'

export const unreachableMessage = "The server can't be reached. Check that the API is running, then try again."

export interface ApiClientOptions {
  // The token lives in memory only, in the session's state (D-060): never in localStorage or sessionStorage.
  getToken: () => string | null
  // Called when the session is over: the API answered 401 to a request that carried the session's
  // token, or 403 "Employee deactivated" (D-052), after which every request of this caller is refused.
  // Not for the login screen's own check of a new token: no session has started yet.
  onUnauthorized: (reason: SessionEndReason) => void
}

export type ApiClient = ReturnType<typeof createApiClient>

export function createApiClient({ getToken, onUnauthorized }: ApiClientOptions) {
  async function request<T>(method: string, path: string, body?: unknown, tokenOverride?: string): Promise<T> {
    const headers: Record<string, string> = { Accept: 'application/json' }
    const token = tokenOverride ?? getToken()
    const sessionToken = token !== null && tokenOverride === undefined
    if (token) headers.Authorization = `Bearer ${token}`
    if (body !== undefined) headers['Content-Type'] = 'application/json'

    let response: Response
    try {
      response = await fetch(path, {
        method,
        headers,
        body: body === undefined ? undefined : JSON.stringify(body),
      })
    } catch {
      throw new ApiError(0, null, unreachableMessage)
    }

    if (response.ok) {
      return (response.status === 204 ? undefined : await response.json()) as T
    }

    const problem = await readProblem(response)
    if (problem === null && response.status >= 500) {
      // No problem body: the dev proxy, not the API, answered (D-067).
      throw new ApiError(0, null, unreachableMessage)
    }
    if (response.status === 401 && sessionToken) onUnauthorized('expired')
    if (response.status === 403 && sessionToken && problem?.title === deactivatedTitle) onUnauthorized('deactivated')
    throw new ApiError(response.status, problem, messageFor(response.status, problem))
  }

  return {
    login: (email: string, password: string) =>
      request<LoginResponse>('POST', '/api/auth/login', { email, password }),
    // Login passes the new token before the session holds it.
    me: (token?: string) => request<Me>('GET', '/api/me', undefined, token),
    current: () => request<ClockState>('GET', '/api/shifts/current'),
    // No body and no time: the server takes the time from the time provider (the time rule).
    clockIn: () => request<ClockState>('POST', '/api/shifts/clock-in'),
    clockOut: () => request<ClockState>('POST', '/api/shifts/clock-out'),
    history: (page: number, pageSize: number) =>
      request<Page<Shift>>('GET', `/api/shifts?page=${page}&pageSize=${pageSize}`),
    overdue: () => request<OverdueShifts>('GET', '/api/admin/shifts/overdue'),
    employees: () => request<EmployeeSummary[]>('GET', '/api/admin/employees'),
    createEmployee: (employee: NewEmployee) => request<EmployeeSummary>('POST', '/api/admin/employees', employee),
    deactivate: (id: number) => request<EmployeeSummary>('POST', `/api/admin/employees/${id}/deactivate`),
    reactivate: (id: number) => request<EmployeeSummary>('POST', `/api/admin/employees/${id}/reactivate`),
    // The month is computed on the server, in the company's zone (D-069); no month means the current one.
    employeeMonth: (id: number, month?: string) =>
      request<EmployeeMonth>(
        'GET',
        `/api/admin/employees/${id}/shifts${month ? `?month=${encodeURIComponent(month)}` : ''}`,
      ),
    request,
  }
}

async function readProblem(response: Response): Promise<ProblemDetails | null> {
  const type = response.headers.get('Content-Type') ?? ''
  if (!type.includes('json')) return null
  try {
    return (await response.json()) as ProblemDetails
  } catch {
    return null
  }
}

function messageFor(status: number, problem: ProblemDetails | null): string {
  if (problem?.errors) {
    const first = Object.values(problem.errors).flat()[0]
    if (first) return first
  }
  return problem?.detail ?? problem?.title ?? `The request failed (${status}).`
}
