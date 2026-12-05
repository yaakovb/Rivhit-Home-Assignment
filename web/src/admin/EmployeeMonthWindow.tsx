import { useEffect, useState } from 'react'
import { ApiError, type ApiClient } from '../api/client'
import type { EmployeeMonth } from '../api/types'
import { formatDuration } from '../format'
import ShiftTable from '../ShiftTable'

interface EmployeeMonthWindowProps {
  api: ApiClient
  employeeId: number
  onClose: () => void
}

// One employee's shifts and total for a month (D-069). The server picks the shifts and adds the
// total in the company's zone; this window only shows them.
export default function EmployeeMonthWindow({ api, employeeId, onClose }: EmployeeMonthWindowProps) {
  // undefined: the current month, which the server decides.
  const [month, setMonth] = useState<string | undefined>(undefined)
  const [data, setData] = useState<EmployeeMonth | null>(null)
  const [error, setError] = useState<string | null>(null)

  // The data on screen is for the picked month only: while another loads, or after it failed,
  // the old month's total and shifts aren't shown next to the new choice.
  const shown = data && (month === undefined || data.month === month) ? data : null

  useEffect(() => {
    let live = true
    api.employeeMonth(employeeId, month).then(
      (d) => {
        if (!live) return
        setData(d)
        setError(null)
      },
      (e: unknown) => live && e instanceof ApiError && e.status !== 401 && setError(e.message),
    )
    return () => {
      live = false
    }
  }, [api, employeeId, month])

  return (
    <div className="overlay">
      <div role="dialog" aria-modal="true" aria-labelledby="month-title" className="card window">
        <div className="window-head">
          <h2 id="month-title">
            {data ? data.employeeName : 'Shifts'}
            {data && !data.isActive && <span className="muted"> (deactivated)</span>}
          </h2>
          <button type="button" className="secondary" onClick={onClose}>
            Close
          </button>
        </div>
        {error && <p role="alert" className="error">{error}</p>}
        {data && (
          <>
            <label>
              Month{' '}
              <select value={month ?? data.month} onChange={(e) => setMonth(e.target.value)}>
                {data.months.map((m) => (
                  <option key={m} value={m}>
                    {m}
                  </option>
                ))}
              </select>
            </label>
            {shown ? (
              <>
                <p>
                  Total: <strong data-testid="month-total">{formatDuration(shown.totalSeconds)}</strong>
                  {shown.openShifts > 0 && (
                    <span className="muted">
                      {' '}
                      ({shown.openShifts} open {shown.openShifts === 1 ? 'shift' : 'shifts'} not counted)
                    </span>
                  )}
                </p>
                <ShiftTable shifts={shown.shifts} timeZone={shown.timeZone} />
              </>
            ) : (
              !error && <p className="muted">Loading…</p>
            )}
          </>
        )}
      </div>
    </div>
  )
}
