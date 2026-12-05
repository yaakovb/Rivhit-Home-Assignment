import type { Shift } from './api/types'
import { formatDateTime, formatDuration } from './format'

interface ShiftTableProps {
  shifts: Shift[]
  timeZone: string
  showSeconds?: boolean
}

// A list of shifts, with every time in the company's zone (D-018).
export default function ShiftTable({ shifts, timeZone, showSeconds = false }: ShiftTableProps) {
  if (shifts.length === 0) return <p className="muted">No shifts yet.</p>
  return (
    <table className="shifts">
      <thead>
        <tr>
          <th scope="col">Clock in</th>
          <th scope="col">Clock out</th>
          <th scope="col">Duration</th>
        </tr>
      </thead>
      <tbody>
        {shifts.map((shift) => (
          <tr key={shift.id}>
            <td>{formatDateTime(shift.clockInUtc, timeZone)}</td>
            <td>
              {shift.clockOutUtc ? formatDateTime(shift.clockOutUtc, timeZone) : <em>open</em>}
              {shift.clockOutSource === 'correction' && <span className="muted"> (corrected by an admin)</span>}
              {shift.isOverdue && <span className="error"> (open more than 12 hours)</span>}
            </td>
            <td>{shift.durationSeconds === null ? '—' : formatDuration(shift.durationSeconds, showSeconds)}</td>
          </tr>
        ))}
      </tbody>
    </table>
  )
}
