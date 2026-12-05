---
paths:
  - "web/**"
---

# Frontend standards

Conventions for the React app in `web/`. The UI is simple on purpose; the backend owns every rule that matters. If a task would break one of these, stop and ask the user instead of working around it.

## Time (the brief's hard constraint)

- **Never** use the browser's clock for a clock record. No `new Date()`, `Date.now()` or `performance.now()` value is ever sent to the API. A clock-in or clock-out request carries no timestamp; the server takes the time from `ITimeSource`.
- Show every time in the **company's** time zone, which the API returns (D-018), formatted with the browser's locale (`Intl.DateTimeFormat` with `timeZone`), never in the browser's own zone.
- Times from the API are UTC (ISO 8601 with `Z`). Don't compute durations in the browser from formatted local times.

## Clock button

- One button, driven by `GET /api/shifts/current` (D-016). It calls the endpoint that matches what it showed. On `409`, refresh the state instead of retrying the other action.
- On `503` (no time provider available), tell the user to try again. Never fall back to a local time.

## Security

- Keep the access token in memory only, never in `localStorage` or `sessionStorage` (D-060). Reloading the page means logging in again.
- The UI hiding a button is not authorization; the server checks every request (`security-standards`).
- No personal data or tokens in `console.log`.
