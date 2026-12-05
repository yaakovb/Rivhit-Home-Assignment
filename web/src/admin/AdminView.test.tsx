import { render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { createApiClient } from '../api/client'
import { json, problem, stubFetch, type SentRequest } from '../test/http'
import AdminView from './AdminView'

afterEach(() => vi.unstubAllGlobals())

const zone = 'Europe/Zurich'
const ada = { id: 1, email: 'admin@demo.example', fullName: 'Ada Admin', role: 'CompanyAdmin', isActive: true, hasPassword: true }
const ben = { id: 3, email: 'ben@demo.example', fullName: 'Ben Keller', role: 'Employee', isActive: true, hasPassword: true }
const shift = (id: number, inUtc: string, outUtc: string | null, seconds: number | null) => ({
  id,
  clockInUtc: inUtc,
  clockInSource: 'time.now',
  clockOutUtc: outUtc,
  clockOutSource: outUtc ? 'time.now' : null,
  durationSeconds: seconds,
  isOverdue: false,
})
const months = ['2026-12', '2026-11', '2026-10']
const december = {
  employeeId: 3,
  employeeName: 'Ben Keller',
  isActive: true,
  month: '2026-12',
  months,
  shifts: [shift(9, '2026-12-01T07:00:00Z', '2026-12-01T15:00:00Z', 28800), shift(10, '2026-12-02T07:00:00Z', null, null)],
  totalSeconds: 28800,
  openShifts: 1,
  timeZone: zone,
}
const october = { ...december, month: '2026-10', shifts: [shift(5, '2026-10-24T22:00:00Z', '2026-10-25T05:00:00Z', 25200)], totalSeconds: 25200, openShifts: 0 }

function show(handler: (r: SentRequest) => Response | Promise<Response> | undefined = () => undefined) {
  const sent = stubFetch((r) => {
    const answer = handler(r)
    if (answer) return answer
    if (r.path === '/api/admin/shifts/overdue') return json(200, { items: [], timeZone: zone })
    if (r.path === '/api/admin/employees' && r.method === 'GET') return json(200, [ada, ben])
    return problem(404, 'Not found')
  })
  render(<AdminView api={createApiClient({ getToken: () => 'token', onUnauthorized: vi.fn() })} />)
  return { sent, user: userEvent.setup() }
}

describe('the overdue list', () => {
  it("names each forgotten clock-out with its clock-in in the company's zone", async () => {
    show((r) =>
      r.path === '/api/admin/shifts/overdue'
        ? json(200, { items: [{ employeeId: 3, employeeName: 'Ben Keller', shift: { ...shift(7, '2026-12-14T06:00:00Z', null, null), isOverdue: true } }], timeZone: zone })
        : undefined,
    )
    const item = (await screen.findByText('Ben Keller', { selector: 'li > strong' })).closest('li')
    expect(item?.textContent).toMatch(/\b0?7:00\b/)
    expect(screen.getByText(/through the API/)).toBeInTheDocument()
  })

  it('says when nothing is overdue', async () => {
    show()
    expect(await screen.findByText(/No shift has been open for more than 12 hours/)).toBeInTheDocument()
  })
})

describe('employees', () => {
  it('lists the employees', async () => {
    show()
    const table = await screen.findByRole('table')
    expect(within(table).getByText('admin@demo.example')).toBeInTheDocument()
    expect(within(table).getByText('Ben Keller')).toBeInTheDocument()
  })

  it('creates an employee with the form as JSON and reloads the list', async () => {
    let list = [ada]
    const { sent, user } = show((r) => {
      if (r.path === '/api/admin/employees' && r.method === 'GET') return json(200, list)
      if (r.path === '/api/admin/employees' && r.method === 'POST') {
        list = [ada, ben]
        return json(201, ben)
      }
    })
    await screen.findByText('Ada Admin')
    await user.type(screen.getByLabelText('Full name'), 'Ben Keller')
    await user.type(screen.getByLabelText('Email'), 'ben@demo.example')
    await user.type(screen.getByLabelText('Initial password'), 'a long password')
    await user.click(screen.getByRole('button', { name: 'Add' }))

    expect(await screen.findByRole('status')).toHaveTextContent('Ben Keller can now log in')
    expect(await screen.findByText('ben@demo.example')).toBeInTheDocument()
    const post = sent.find((r) => r.method === 'POST')
    expect(JSON.parse(post?.body ?? '')).toEqual({ email: 'ben@demo.example', fullName: 'Ben Keller', role: 'Employee', password: 'a long password' })
  })

  it("shows the API's 409 when the email is taken", async () => {
    const { user } = show((r) =>
      r.method === 'POST' ? problem(409, 'Email in use', 'This email is already used by an employee.') : undefined,
    )
    await screen.findByText('Ada Admin')
    await user.type(screen.getByLabelText('Full name'), 'Copy')
    await user.type(screen.getByLabelText('Email'), 'ben@demo.example')
    await user.type(screen.getByLabelText('Initial password'), 'a long password')
    await user.click(screen.getByRole('button', { name: 'Add' }))
    expect(await screen.findByRole('alert')).toHaveTextContent('This email is already used by an employee.')
  })

  it('deactivates after confirmation', async () => {
    vi.spyOn(window, 'confirm').mockReturnValue(true)
    let list = [ada, ben]
    const { sent, user } = show((r) => {
      if (r.path === '/api/admin/employees' && r.method === 'GET') return json(200, list)
      if (r.path === '/api/admin/employees/3/deactivate') {
        list = [ada, { ...ben, isActive: false }]
        return json(200, list[1])
      }
    })
    await user.click(await screen.findByRole('button', { name: 'Deactivate Ben Keller' }))
    expect(await screen.findByText('Deactivated')).toBeInTheDocument()
    expect(sent.filter((r) => r.method === 'POST').map((r) => r.path)).toEqual(['/api/admin/employees/3/deactivate'])
  })

  it('sends nothing when the deactivation is not confirmed', async () => {
    vi.spyOn(window, 'confirm').mockReturnValue(false)
    const { sent, user } = show()
    await user.click(await screen.findByRole('button', { name: 'Deactivate Ben Keller' }))
    expect(sent.some((r) => r.method === 'POST')).toBe(false)
  })

  it('reactivates a deactivated employee without asking', async () => {
    const confirm = vi.spyOn(window, 'confirm')
    let list = [ada, { ...ben, isActive: false }]
    const { sent, user } = show((r) => {
      if (r.path === '/api/admin/employees' && r.method === 'GET') return json(200, list)
      if (r.path === '/api/admin/employees/3/reactivate') {
        list = [ada, ben]
        return json(200, ben)
      }
    })
    const button = await screen.findByRole('button', { name: 'Reactivate Ben Keller' })
    expect(screen.queryByRole('button', { name: 'Deactivate Ben Keller' })).not.toBeInTheDocument()
    await user.click(button)
    expect(await screen.findByRole('button', { name: 'Deactivate Ben Keller' })).toBeInTheDocument()
    expect(sent.filter((r) => r.method === 'POST').map((r) => r.path)).toEqual(['/api/admin/employees/3/reactivate'])
    expect(confirm).not.toHaveBeenCalled()
  })

  it("shows the API's 409 for the last active admin", async () => {
    vi.spyOn(window, 'confirm').mockReturnValue(true)
    const { user } = show((r) =>
      r.path === '/api/admin/employees/1/deactivate'
        ? problem(409, 'Last active admin', "The company's last active admin can't be deactivated; create another admin first.")
        : undefined,
    )
    await user.click(await screen.findByRole('button', { name: 'Deactivate Ada Admin' }))
    expect(await screen.findByRole('alert')).toHaveTextContent("last active admin can't be deactivated")
  })
})

describe("an employee's month", () => {
  function withMonths() {
    return show((r) => {
      if (r.path === '/api/admin/employees/3/shifts') return json(200, december)
      if (r.path === '/api/admin/employees/3/shifts?month=2026-10') return json(200, october)
    })
  }

  it("opens on the current month with the API's total and shifts", async () => {
    const { sent, user } = withMonths()
    await user.click(await screen.findByRole('button', { name: 'Ben Keller' }))

    const window = await screen.findByRole('dialog')
    expect(await within(window).findByTestId('month-total')).toHaveTextContent('8 h 00 min')
    expect(within(window).getByText(/1 open shift not counted/)).toBeInTheDocument()
    expect(within(window).getAllByRole('row')).toHaveLength(3) // the header and two shifts
    expect(sent.some((r) => r.path === '/api/admin/employees/3/shifts')).toBe(true)
  })

  it('loads the month picked from the drop-down of the months the API offers', async () => {
    const { sent, user } = withMonths()
    await user.click(await screen.findByRole('button', { name: 'Ben Keller' }))
    const window = await screen.findByRole('dialog')
    const select = await within(window).findByRole('combobox')
    expect(within(select).getAllByRole('option').map((o) => o.textContent)).toEqual(months)

    await user.selectOptions(select, '2026-10')

    expect(await within(window).findByText('7 h 00 min', { selector: 'strong' })).toBeInTheDocument()
    expect(sent.some((r) => r.path === '/api/admin/employees/3/shifts?month=2026-10')).toBe(true)
  })

  it('shows the picked month at once, and not the old total while it loads', async () => {
    let answerOctober: (r: Response) => void = () => {}
    const { user } = show((r) => {
      if (r.path === '/api/admin/employees/3/shifts') return json(200, december)
      if (r.path === '/api/admin/employees/3/shifts?month=2026-10') return new Promise<Response>((resolve) => (answerOctober = resolve))
    })
    await user.click(await screen.findByRole('button', { name: 'Ben Keller' }))
    const window = await screen.findByRole('dialog')
    await within(window).findByTestId('month-total')

    await user.selectOptions(within(window).getByRole('combobox'), '2026-10')

    expect(within(window).getByRole('combobox')).toHaveValue('2026-10')
    expect(within(window).queryByTestId('month-total')).not.toBeInTheDocument()
    expect(within(window).getByText('Loading…')).toBeInTheDocument()
    answerOctober(json(200, october))
    expect(await within(window).findByTestId('month-total')).toHaveTextContent('7 h 00 min')
  })

  it("shows a failed month's error without the previous month's numbers", async () => {
    const { user } = show((r) => {
      if (r.path === '/api/admin/employees/3/shifts') return json(200, december)
      if (r.path === '/api/admin/employees/3/shifts?month=2026-11') return problem(400, 'Month out of range', 'No such month.')
    })
    await user.click(await screen.findByRole('button', { name: 'Ben Keller' }))
    const window = await screen.findByRole('dialog')
    await within(window).findByTestId('month-total')

    await user.selectOptions(within(window).getByRole('combobox'), '2026-11')

    expect(await within(window).findByRole('alert')).toHaveTextContent('No such month.')
    expect(within(window).queryByTestId('month-total')).not.toBeInTheDocument()
    expect(within(window).queryByRole('table')).not.toBeInTheDocument()
  })

  it('closes', async () => {
    const { user } = withMonths()
    await user.click(await screen.findByRole('button', { name: 'Ben Keller' }))
    await user.click(within(await screen.findByRole('dialog')).getByRole('button', { name: 'Close' }))
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument()
  })
})
