import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, describe, expect, it, vi } from 'vitest'
import App, { deactivatedNotice, sessionEndedNotice } from './App'
import { adminMe, employeeMe, json, loginOk, problem, stubFetch, type SentRequest } from './test/http'

afterEach(() => vi.unstubAllGlobals())

async function logIn(email = 'employee@demo.example', password = 'right-password') {
  const user = userEvent.setup()
  render(<App />)
  await user.type(screen.getByLabelText('Email'), email)
  await user.type(screen.getByLabelText('Password'), password)
  await user.click(screen.getByRole('button', { name: 'Log in' }))
  return user
}

function api(me: object) {
  return (r: SentRequest) => {
    if (r.path === '/api/auth/login') return json(200, loginOk)
    if (r.path === '/api/me') return json(200, me)
    if (r.path === '/api/shifts/current') return json(200, { isClockedIn: false, shift: null, timeZone: 'Europe/Zurich' })
    if (r.path.startsWith('/api/shifts?')) return json(200, { items: [], page: 1, pageSize: 10, totalCount: 0, timeZone: 'Europe/Zurich' })
    if (r.path === '/api/admin/shifts/overdue') return json(200, { items: [], timeZone: 'Europe/Zurich' })
    if (r.path === '/api/admin/employees') return json(200, [])
    return problem(404, 'Not Found')
  }
}

describe('login', () => {
  it("logs in and shows the caller's name, company and role", async () => {
    const sent = stubFetch(api(employeeMe))
    await logIn()
    expect(await screen.findByText('Ben Keller')).toBeInTheDocument()
    expect(screen.getByText(/Demo · Employee/)).toBeInTheDocument()
    expect(sent.find((r) => r.path === '/api/me')?.headers.Authorization).toBe('Bearer token-123')
  })

  it('shows the admin screens to a company admin', async () => {
    stubFetch(api(adminMe))
    await logIn('admin@demo.example')
    expect(await screen.findByText(/Company admin/)).toBeInTheDocument()
    expect(screen.getByRole('heading', { name: 'Employees' })).toBeInTheDocument()
    expect(screen.getByRole('heading', { name: 'Forgotten clock-outs' })).toBeInTheDocument()
  })

  it('shows no admin screen to an employee, and calls no admin endpoint', async () => {
    const sent = stubFetch(api(employeeMe))
    await logIn()
    await screen.findByText('Ben Keller')
    await screen.findByRole('heading', { name: 'My clock' })
    expect(screen.queryByRole('heading', { name: 'Employees' })).not.toBeInTheDocument()
    expect(screen.queryByRole('heading', { name: 'Forgotten clock-outs' })).not.toBeInTheDocument()
    expect(sent.some((r) => r.path.startsWith('/api/admin'))).toBe(false)
  })

  it("shows the API's message on a wrong password and stays on the login", async () => {
    stubFetch(() => problem(401, 'Login failed', 'The email or password is wrong.'))
    await logIn('employee@demo.example', 'wrong-password')
    expect(await screen.findByRole('alert')).toHaveTextContent('The email or password is wrong.')
    expect(screen.getByRole('button', { name: 'Log in' })).toBeEnabled()
  })

  it('keeps the token out of browser storage', async () => {
    stubFetch(api(employeeMe))
    await logIn()
    await screen.findByText('Ben Keller')
    expect(localStorage.length).toBe(0)
    expect(sessionStorage.length).toBe(0)
  })

  it('logs out back to the login, and the next request carries no token', async () => {
    const sent = stubFetch(api(employeeMe))
    const user = await logIn()
    await user.click(await screen.findByRole('button', { name: 'Log out' }))
    expect(screen.getByRole('button', { name: 'Log in' })).toBeInTheDocument()
    expect(screen.queryByText('Ben Keller')).not.toBeInTheDocument()

    // The next login, sent after logging out, must not carry the old token.
    const before = sent.length
    await user.type(screen.getByLabelText('Email'), 'employee@demo.example')
    await user.type(screen.getByLabelText('Password'), 'right-password')
    await user.click(screen.getByRole('button', { name: 'Log in' }))
    await screen.findByText('Ben Keller')
    const login = sent.slice(before).find((r) => r.path === '/api/auth/login')
    expect(login).toBeDefined()
    expect(login?.headers.Authorization).toBeUndefined()
  })

  it('returns to the login when the caller is deactivated mid-session', async () => {
    stubFetch((r) => {
      if (r.path === '/api/shifts/current') return problem(403, 'Employee deactivated', "A deactivated employee can't use the time clock.")
      return api(employeeMe)(r)
    })
    await logIn()
    expect(await screen.findByText(deactivatedNotice)).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Log in' })).toBeInTheDocument()
  })

  it("shows the login's own failed check as a login error, not as an ended session", async () => {
    stubFetch((r) => {
      if (r.path === '/api/me') return problem(401, 'Unauthorized', 'The token was refused.')
      return api(employeeMe)(r)
    })
    await logIn()
    expect(await screen.findByRole('alert')).toHaveTextContent('The token was refused.')
    expect(screen.queryByText(sessionEndedNotice)).not.toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Log in' })).toBeEnabled()
  })

  it('returns to the login when the API answers 401 to a later request', async () => {
    stubFetch((r) => {
      if (r.path === '/api/shifts/current') return problem(401, 'Unauthorized')
      return api(employeeMe)(r)
    })
    await logIn()
    expect(await screen.findByText(sessionEndedNotice)).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Log in' })).toBeInTheDocument()
    expect(screen.queryByText('Ben Keller')).not.toBeInTheDocument()
  })
})
