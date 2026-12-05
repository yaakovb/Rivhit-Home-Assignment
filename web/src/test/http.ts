import { vi } from 'vitest'

// A stubbed fetch: each test answers requests by method and path, and can read what was sent.

export interface SentRequest {
  method: string
  path: string
  headers: Record<string, string>
  body: string | undefined
}

export type Handler = (request: SentRequest) => Response | Promise<Response>

export function json(status: number, body: unknown): Response {
  return new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } })
}

export function problem(status: number, title: string, detail?: string, extra: Record<string, unknown> = {}): Response {
  return new Response(JSON.stringify({ title, status, detail, ...extra }), {
    status,
    headers: { 'Content-Type': 'application/problem+json' },
  })
}

export function stubFetch(handler: Handler) {
  const sent: SentRequest[] = []
  const fetchMock = vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
    const request: SentRequest = {
      method: init?.method ?? 'GET',
      path: String(input),
      headers: { ...(init?.headers as Record<string, string> | undefined) },
      body: init?.body === undefined || init.body === null ? undefined : String(init.body),
    }
    sent.push(request)
    return handler(request)
  })
  vi.stubGlobal('fetch', fetchMock)
  return sent
}

export const employeeMe = {
  employeeId: 2,
  email: 'employee@demo.example',
  fullName: 'Ben Keller',
  role: 'Employee',
  companyId: 1,
  companyName: 'Demo',
  timeZone: 'Europe/Zurich',
}

export const adminMe = { ...employeeMe, employeeId: 1, email: 'admin@demo.example', fullName: 'Ada Admin', role: 'CompanyAdmin' }

export const loginOk = { accessToken: 'token-123', tokenType: 'Bearer', expiresAtUtc: '2026-12-06T03:00:00Z' }
