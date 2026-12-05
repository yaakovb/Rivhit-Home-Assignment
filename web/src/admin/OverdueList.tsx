import { useEffect, useState } from 'react'
import { ApiError, type ApiClient } from '../api/client'
import type { OverdueShifts } from '../api/types'
import { formatDateTime } from '../format'

// Open shifts clocked in more than 12 hours ago (D-014): probably forgotten clock-outs.
export default function OverdueList({ api, version }: { api: ApiClient; version: number }) {
  const [overdue, setOverdue] = useState<OverdueShifts | null>(null)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    let live = true
    api.overdue().then(
      (o) => live && setOverdue(o),
      (e: unknown) => live && e instanceof ApiError && e.status !== 401 && setError(e.message),
    )
    return () => {
      live = false
    }
  }, [api, version])

  return (
    <section className="card">
      <h2>Forgotten clock-outs</h2>
      {error && <p role="alert" className="error">{error}</p>}
      {overdue && overdue.items.length === 0 && <p className="muted">No shift has been open for more than 12 hours.</p>}
      {overdue && overdue.items.length > 0 && (
        <>
          <ul>
            {overdue.items.map((item) => (
              <li key={item.shift.id}>
                <strong>{item.employeeName}</strong>: open since {formatDateTime(item.shift.clockInUtc, overdue.timeZone)}
                <span className="muted"> (shift {item.shift.id})</span>
              </li>
            ))}
          </ul>
          <p className="muted">
            To close one, state the real end time and a reason through the API:{' '}
            <code>POST /api/admin/shifts/&#123;id&#125;/close</code> (see the README). It is recorded as a correction, with an
            audit entry.
          </p>
        </>
      )}
    </section>
  )
}
