// Every time is shown in the company's zone, which the API returns, never in the browser's own zone
// (D-018). The browser's locale only decides the format. The zone's name or offset (CET or CEST, or GMT+1
// or GMT+2, by locale) tells apart the two identical local hours of the autumn DST night.

export function formatDateTime(utc: string, timeZone: string, locale?: string): string {
  return new Intl.DateTimeFormat(locale, {
    timeZone,
    year: 'numeric',
    month: 'short',
    day: 'numeric',
    hour: '2-digit',
    minute: '2-digit',
    timeZoneName: 'short',
  }).format(new Date(utc))
}

// A duration from the API's durationSeconds, which it computes from the UTC instants (D-017).
// The employee's own history shows the seconds too; the admin's month shows hours and minutes.
export function formatDuration(seconds: number, withSeconds = false): string {
  const totalMinutes = Math.floor(seconds / 60)
  const hours = Math.floor(totalMinutes / 60)
  const minutes = totalMinutes % 60
  const text = `${hours} h ${String(minutes).padStart(2, '0')} min`
  return withSeconds ? `${text} ${String(seconds % 60).padStart(2, '0')} s` : text
}
