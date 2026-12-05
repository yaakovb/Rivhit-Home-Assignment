import { describe, expect, it } from 'vitest'
import { formatDateTime, formatDuration } from './format'

describe('formatDateTime', () => {
  it('runs in a process zone far from Zurich, so the tests below can catch the browser zone', () => {
    expect(Intl.DateTimeFormat().resolvedOptions().timeZone).toBe('Pacific/Kiritimati')
  })

  it("shows a winter instant in the company's zone, as CET", () => {
    const text = formatDateTime('2026-12-14T06:00:00Z', 'Europe/Zurich', 'en-GB')
    expect(text).toContain('14 Dec 2026')
    expect(text).toContain('07:00')
    expect(text).toContain('CET')
  })

  it("shows a summer instant in the company's zone, as CEST", () => {
    const text = formatDateTime('2026-07-01T06:00:00Z', 'Europe/Zurich', 'en-GB')
    expect(text).toContain('08:00')
    expect(text).toContain('CEST')
  })

  it('tells apart the two 02:30s of the autumn DST night', () => {
    const first = formatDateTime('2026-10-25T00:30:00Z', 'Europe/Zurich', 'en-GB')
    const second = formatDateTime('2026-10-25T01:30:00Z', 'Europe/Zurich', 'en-GB')
    expect(first).toContain('02:30')
    expect(second).toContain('02:30')
    expect(first).toContain('CEST')
    expect(second).toContain('CET')
    expect(first).not.toBe(second)
  })

  it('uses whatever zone the company has', () => {
    expect(formatDateTime('2026-12-14T06:00:00Z', 'America/New_York', 'en-GB')).toContain('01:00')
  })
})

describe('formatDuration', () => {
  it.each([
    [28800, '8 h 00 min'],
    [3599, '0 h 59 min'],
    [0, '0 h 00 min'],
    [90061, '25 h 01 min'],
  ])('formats %i seconds as %s', (seconds, text) => {
    expect(formatDuration(seconds)).toBe(text)
  })

  it.each([
    [28805, '8 h 00 min 05 s'],
    [1, '0 h 00 min 01 s'],
    [3599, '0 h 59 min 59 s'],
  ])('with seconds, formats %i seconds as %s', (seconds, text) => {
    expect(formatDuration(seconds, true)).toBe(text)
  })
})
