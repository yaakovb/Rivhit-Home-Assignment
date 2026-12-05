import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { createApiClient } from './api/client'
import EmployeeView from './EmployeeView'
import { json, problem, stubFetch, type SentRequest } from './test/http'

afterEach(() => vi.unstubAllGlobals())

const zone = 'Europe/Zurich'
const openShift = {
  id: 7,
  clockInUtc: '2026-12-14T06:00:00Z', // 07:00 in Zurich; 20:00 in the test process's zone
  clockInSource: 'time.now',
  clockOutUtc: null,
  clockOutSource: null,
  durationSeconds: null,
  isOverdue: false,
}
const closedShift = { ...openShift, clockOutUtc: '2026-12-14T14:00:00Z', clockOutSource: 'time.now', durationSeconds: 28800 }
const notClockedIn = { isClockedIn: false, shift: null, timeZone: zone }
const clockedIn = { isClockedIn: true, shift: openShift, timeZone: zone }
const emptyPage = { items: [], page: 1, pageSize: 10, totalCount: 0, timeZone: zone }

function show(handler: (r: SentRequest) => Response | undefined) {
  const sent = stubFetch((r) => {
    const answer = handler(r)
    if (answer) return answer
    if (r.path.startsWith('/api/shifts?')) return json(200, emptyPage)
    return problem(404, 'Not Found')
  })
  const api = createApiClient({ getToken: () => 'token', onUnauthorized: vi.fn() })
  render(<EmployeeView api={api} />)
  return { sent, user: userEvent.setup() }
}

const posts = (sent: SentRequest[]) => sent.filter((r) => r.method === 'POST')

describe('the clock button', () => {
  it('clocks in with a request that carries no body and no time', async () => {
    let state: object = notClockedIn
    const { sent, user } = show((r) => {
      if (r.path === '/api/shifts/current') return json(200, state)
      if (r.path === '/api/shifts/clock-in') {
        state = clockedIn
        return json(201, clockedIn)
      }
    })
    await user.click(await screen.findByRole('button', { name: 'Clock in' }))
    expect(await screen.findByRole('button', { name: 'Clock out' })).toBeInTheDocument()

    const [clockInRequest] = posts(sent)
    expect(clockInRequest?.path).toBe('/api/shifts/clock-in')
    expect(clockInRequest?.body).toBeUndefined()
    expect(clockInRequest?.headers['Content-Type']).toBeUndefined()
  })

  it('clocks out with a request that carries no body', async () => {
    const { sent, user } = show((r) => {
      if (r.path === '/api/shifts/current') return json(200, clockedIn)
      if (r.path === '/api/shifts/clock-out') return json(200, { isClockedIn: false, shift: closedShift, timeZone: zone })
    })
    await user.click(await screen.findByRole('button', { name: 'Clock out' }))
    expect(await screen.findByRole('button', { name: 'Clock in' })).toBeInTheDocument()
    expect(posts(sent)).toHaveLength(1)
    expect(posts(sent)[0]?.body).toBeUndefined()
  })

  it("shows the open shift's clock-in in the company's zone, not the process's", async () => {
    show((r) => (r.path === '/api/shifts/current' ? json(200, clockedIn) : undefined))
    const line = await screen.findByText(/Clocked in since/)
    expect(line.textContent).toMatch(/\b0?7:00\b/)
    expect(line.textContent).not.toMatch(/\b(20:00|0?8:00 PM)\b/)
  })

  it('on 409, shows the state the API returned and does not retry the other action', async () => {
    const { sent, user } = show((r) => {
      if (r.path === '/api/shifts/current') return json(200, notClockedIn)
      if (r.path === '/api/shifts/clock-in')
        return problem(409, 'Already clocked in', 'A shift is already open.', { state: clockedIn })
    })
    await user.click(await screen.findByRole('button', { name: 'Clock in' }))
    expect(await screen.findByRole('button', { name: 'Clock out' })).toBeInTheDocument()
    expect(screen.getByRole('status')).toHaveTextContent('A shift is already open.')
    expect(posts(sent).map((r) => r.path)).toEqual(['/api/shifts/clock-in'])
  })

  it('on 409 without a state, reads the current state again', async () => {
    let state: object = notClockedIn
    show((r) => {
      if (r.path === '/api/shifts/current') return json(200, state)
      if (r.path === '/api/shifts/clock-in') {
        state = clockedIn
        return problem(409, 'Already clocked in', 'A shift is already open.')
      }
    })
    await userEvent.setup().click(await screen.findByRole('button', { name: 'Clock in' }))
    expect(await screen.findByRole('button', { name: 'Clock out' })).toBeInTheDocument()
  })

  it('on 503, asks to try again, keeps the state and records nothing locally', async () => {
    const { sent, user } = show((r) => {
      if (r.path === '/api/shifts/current') return json(200, notClockedIn)
      if (r.path === '/api/shifts/clock-in')
        return problem(503, 'Time service unavailable', "The time service didn't answer, so nothing was recorded. Try again.")
    })
    await user.click(await screen.findByRole('button', { name: 'Clock in' }))
    expect(await screen.findByRole('alert')).toHaveTextContent(/try again/i)
    expect(screen.getByRole('button', { name: 'Clock in' })).toBeEnabled()
    expect(posts(sent)).toHaveLength(1)
  })

  it('asks before clocking out an overdue shift, and sends nothing when cancelled', async () => {
    const confirm = vi.spyOn(window, 'confirm').mockReturnValue(false)
    const { sent, user } = show((r) =>
      r.path === '/api/shifts/current' ? json(200, { ...clockedIn, shift: { ...openShift, isOverdue: true } }) : undefined,
    )
    await user.click(await screen.findByRole('button', { name: 'Clock out' }))
    expect(confirm).toHaveBeenCalledOnce()
    expect(confirm.mock.calls[0]?.[0]).toMatch(/can't be corrected/)
    expect(posts(sent)).toHaveLength(0)
  })

  it('clocks out an overdue shift when confirmed', async () => {
    vi.spyOn(window, 'confirm').mockReturnValue(true)
    const { sent, user } = show((r) => {
      if (r.path === '/api/shifts/current') return json(200, { ...clockedIn, shift: { ...openShift, isOverdue: true } })
      if (r.path === '/api/shifts/clock-out') return json(200, { isClockedIn: false, shift: closedShift, timeZone: zone })
    })
    await user.click(await screen.findByRole('button', { name: 'Clock out' }))
    expect(await screen.findByRole('button', { name: 'Clock in' })).toBeInTheDocument()
    expect(posts(sent).map((r) => r.path)).toEqual(['/api/shifts/clock-out'])
  })

  it('asks about a shift that became overdue after the page loaded', async () => {
    const confirm = vi.spyOn(window, 'confirm').mockReturnValue(false)
    let reads = 0
    const { sent, user } = show((r) => {
      if (r.path !== '/api/shifts/current') return undefined
      reads++
      return json(200, reads === 1 ? clockedIn : { ...clockedIn, shift: { ...openShift, isOverdue: true } })
    })
    await user.click(await screen.findByRole('button', { name: 'Clock out' }))
    expect(confirm).toHaveBeenCalledOnce()
    expect(posts(sent)).toHaveLength(0)
  })

  it('refreshes instead of clocking out a shift that was closed elsewhere', async () => {
    let reads = 0
    const { sent, user } = show((r) => {
      if (r.path !== '/api/shifts/current') return undefined
      reads++
      return json(200, reads === 1 ? clockedIn : notClockedIn)
    })
    await user.click(await screen.findByRole('button', { name: 'Clock out' }))
    expect(await screen.findByRole('button', { name: 'Clock in' })).toBeInTheDocument()
    expect(screen.getByRole('status')).toHaveTextContent('already closed')
    expect(posts(sent)).toHaveLength(0)
  })

  it('does not ask before clocking out a shift that is not overdue', async () => {
    const confirm = vi.spyOn(window, 'confirm')
    show((r) => {
      if (r.path === '/api/shifts/current') return json(200, clockedIn)
      if (r.path === '/api/shifts/clock-out') return json(200, { isClockedIn: false, shift: closedShift, timeZone: zone })
    })
    await userEvent.setup().click(await screen.findByRole('button', { name: 'Clock out' }))
    expect(await screen.findByRole('button', { name: 'Clock in' })).toBeInTheDocument()
    expect(confirm).not.toHaveBeenCalled()
  })

  it('warns about a shift open for more than 12 hours', async () => {
    show((r) =>
      r.path === '/api/shifts/current'
        ? json(200, { ...clockedIn, shift: { ...openShift, isOverdue: true } })
        : undefined,
    )
    expect(await screen.findByText(/open for more than 12 hours/)).toBeInTheDocument()
  })
})

describe('the history', () => {
  it("lists shifts in the company's zone with the API's duration", async () => {
    show((r) => {
      if (r.path === '/api/shifts/current') return json(200, notClockedIn)
      if (r.path.startsWith('/api/shifts?')) return json(200, { ...emptyPage, items: [closedShift], totalCount: 1 })
    })
    const row = (await screen.findByText('8 h 00 min 00 s')).closest('tr')
    expect(row?.textContent).toMatch(/\b0?7:00\b/)
    expect(row?.textContent).toMatch(/\b(15:00|0?3:00 PM)\b/)
  })

  it('shows a short shift to the second', async () => {
    show((r) => {
      if (r.path === '/api/shifts/current') return json(200, notClockedIn)
      if (r.path.startsWith('/api/shifts?'))
        return json(200, { ...emptyPage, items: [{ ...closedShift, clockOutUtc: '2026-12-14T06:00:07Z', durationSeconds: 7 }], totalCount: 1 })
    })
    expect(await screen.findByText('0 h 00 min 07 s')).toBeInTheDocument()
  })

  it('marks a corrected clock-out', async () => {
    show((r) => {
      if (r.path === '/api/shifts/current') return json(200, notClockedIn)
      if (r.path.startsWith('/api/shifts?'))
        return json(200, { ...emptyPage, items: [{ ...closedShift, clockOutSource: 'correction' }], totalCount: 1 })
    })
    expect(await screen.findByText(/corrected by an admin/)).toBeInTheDocument()
  })

  it('pages through the history', async () => {
    const { sent, user } = show((r) => {
      if (r.path === '/api/shifts/current') return json(200, notClockedIn)
      if (r.path.startsWith('/api/shifts?')) {
        const page = Number(new URL(r.path, 'http://x').searchParams.get('page'))
        return json(200, { ...emptyPage, items: [{ ...closedShift, id: page }], page, totalCount: 25 })
      }
    })
    expect(await screen.findByText('Page 1 of 3')).toBeInTheDocument()
    await user.click(screen.getByRole('button', { name: 'Next' }))
    expect(await screen.findByText('Page 2 of 3')).toBeInTheDocument()
    expect(sent.some((r) => r.path === '/api/shifts?page=2&pageSize=10')).toBe(true)
  })
})
