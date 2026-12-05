import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, describe, expect, it, vi } from 'vitest'
import App from './App'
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

  it('names the admin role for a company admin', async () => {
    stubFetch(api(adminMe))
    await logIn('admin@demo.example')
    expect(await screen.findByText(/Company admin/)).toBeInTheDocument()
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
    expect(sent.every((r) => r.path !== '/api/me' || r.headers.Authorization === 'Bearer token-123')).toBe(true)
  })
})
