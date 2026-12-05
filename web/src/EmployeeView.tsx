import { useCallback, useEffect, useState } from 'react'
import { ApiError, type ApiClient } from './api/client'
import type { ClockState, Page, Shift } from './api/types'
import { formatDateTime } from './format'
import ShiftTable from './ShiftTable'

export const historyPageSize = 10

interface EmployeeViewProps {
  api: ApiClient
}

// The caller's own clock: one button driven by GET /api/shifts/current (D-016), and their history.
export default function EmployeeView({ api }: EmployeeViewProps) {
  const [state, setState] = useState<ClockState | null>(null)
  const [history, setHistory] = useState<Page<Shift> | null>(null)
  const [page, setPage] = useState(1)
  const [busy, setBusy] = useState(false)
  const [message, setMessage] = useState<{ kind: 'error' | 'notice'; text: string } | null>(null)

  // Bumped after a clock action, so the history reloads.
  const [historyVersion, setHistoryVersion] = useState(0)

  const showError = useCallback((e: unknown) => {
    // A 401 has already returned the app to the login.
    if (e instanceof ApiError && e.status !== 401) setMessage({ kind: 'error', text: e.message })
  }, [])

  useEffect(() => {
    let live = true
    api.current().then((s) => live && setState(s), showError)
    return () => {
      live = false
    }
  }, [api, showError])

  useEffect(() => {
    let live = true
    api.history(page, historyPageSize).then((h) => live && setHistory(h), showError)
    return () => {
      live = false
    }
  }, [api, page, historyVersion, showError])

  async function clock() {
    if (!state) return
    setBusy(true)
    setMessage(null)
    try {
      if (state.isClockedIn) {
        // Read the shift again: it may have become overdue, or been closed elsewhere, since the page loaded.
        const latest = await api.current()
        setState(latest)
        if (!latest.isClockedIn) {
          setHistoryVersion((v) => v + 1)
          setMessage({ kind: 'notice', text: 'The shift was already closed. The state is refreshed.' })
          return
        }
        // A forgotten clock-out closed now would record the whole time until now, and a closed shift is
        // never edited (D-065): the admin's correction, with the real end time, is the right fix.
        if (
          latest.shift?.isOverdue &&
          !window.confirm(
            `This shift has been open since ${formatDateTime(latest.shift.clockInUtc, latest.timeZone)}. ` +
              "Clocking out now records it as ending now, and a closed shift can't be corrected. " +
              'If you forgot to clock out, cancel and ask your admin to close it at the real end time. Clock out anyway?',
          )
        )
          return
      }
      // The action matches what the button showed; the request carries no time.
      const action = state.isClockedIn ? api.clockOut : api.clockIn
      setState(await action())
      setHistoryVersion((v) => v + 1)
    } catch (e) {
      if (!(e instanceof ApiError) || e.status === 401) {
        // A 401 has already returned the app to the login.
      } else if (e.status === 409) {
        // Already done elsewhere (a double click, another device): show the real state, don't retry.
        const latest = e.problem?.state as ClockState | undefined
        setState(latest ?? (await api.current().catch(() => state)))
        setHistoryVersion((v) => v + 1)
        setMessage({ kind: 'notice', text: `${e.message} The state is refreshed.` })
      } else if (e.status === 503) {
        // No time provider: nothing was recorded, and there is no fallback to a local time.
        setMessage({ kind: 'error', text: `${e.message} Nothing was recorded; please try again.` })
      } else {
        setMessage({ kind: 'error', text: e.message })
      }
    } finally {
      setBusy(false)
    }
  }

  const lastPage = history ? Math.max(1, Math.ceil(history.totalCount / history.pageSize)) : 1

  return (
    <section className="card">
      <h2>My clock</h2>
      {state === null ? (
        <p className="muted">Loading…</p>
      ) : (
        <>
          <p>
            {state.isClockedIn && state.shift
              ? `Clocked in since ${formatDateTime(state.shift.clockInUtc, state.timeZone)}.`
              : 'Not clocked in.'}
            {state.shift?.isOverdue && (
              <span className="error">
                {' '}
                This shift has been open for more than 12 hours. If you forgot to clock out, ask your admin to close it at
                the real end time: clocking out now records the whole time until now.
              </span>
            )}
          </p>
          <button type="button" className="clock" disabled={busy} onClick={() => void clock()}>
            {state.isClockedIn ? 'Clock out' : 'Clock in'}
          </button>
        </>
      )}
      {message && (
        <p role={message.kind === 'error' ? 'alert' : 'status'} className={message.kind}>
          {message.text}
        </p>
      )}

      <h3>My shifts</h3>
      {history && (
        <>
          <ShiftTable shifts={history.items} timeZone={history.timeZone} showSeconds />
          {history.totalCount > history.pageSize && (
            <div className="pager">
              <button type="button" className="secondary" disabled={page <= 1} onClick={() => setPage(page - 1)}>
                Previous
              </button>
              <span>
                Page {page} of {lastPage}
              </span>
              <button type="button" className="secondary" disabled={page >= lastPage} onClick={() => setPage(page + 1)}>
                Next
              </button>
            </div>
          )}
        </>
      )}
    </section>
  )
}
