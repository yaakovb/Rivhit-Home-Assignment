# API

The HTTP endpoints, one section each. The clock endpoints were built in milestone 4, login in milestone 5; login changed only how the caller is identified, not the clock endpoints. The flow behind them is in [ARCHITECTURE.md](ARCHITECTURE.md#clock-in--out-flow), and the decisions are in [DECISIONS.md](../DECISIONS.md).

## Conventions

- **Base paths:** `/api/auth` and `/api/me` for login and the caller, `/api/shifts` for the caller's shifts, `/api/admin` for the company admin (D-062). JSON, camelCase property names, enums by name (`"CompanyAdmin"`).
- **Times:** every instant is UTC, ISO 8601 with `Z` (D-017). Each response carries the company's `timeZone` (IANA), which the UI uses to show local times.
- **No client times:** no clock endpoint accepts a time. Clock-in and clock-out times come only from the external time provider, for the company's zone (the time rule, D-031). The one exception is the admin's correction of a forgotten clock-out (D-065), below.
- **The caller:** the shift endpoints act on the calling employee's own data; the admin endpoints act on the caller's company. The employee, the company and the role come from the token, never from the body, route or query string. An id in an admin route or query (`employeeId`) only picks within the caller's company: another company's ids are simply not found.
- **Transport:** outside Development and Testing (the integration tests' environment), `http` is redirected to `https` (`307`) and responses carry `Strict-Transport-Security` (D-074). Browsers may call the API cross-origin only from the origins in `Cors:AllowedOrigins` (empty by default), with `GET` and `POST` and the `Authorization` and `Content-Type` headers; the token is a header, so there is no credentials mode.
- **Errors:** `application/problem+json` (`ProblemDetails`, RFC 9457), with `type`, `title`, `status`, usually `detail`, and a `traceId` for the logs.

## Authentication

Log in with `POST /api/auth/login` (below) and send the token on every other request:

```
Authorization: Bearer <accessToken>
```

The token is a JWT signed with HS256, valid for 8 hours (`Jwt:Lifetime`), with no refresh: when it expires, log in again (D-059). It carries the caller's `company_id`, `employee_id` and `role`; the tenant comes only from it. A missing, expired, wrongly signed or altered token gets `401`.

Milestone 4's stand-in headers (`X-Company-Id`, `X-Employee-Id`) are gone and ignored in every environment (D-064).

## Status codes used by every endpoint

| Status | `title` | When |
|--------|---------|------|
| `401` | `Unauthorized` | No valid token |
| `401` | `Unknown caller` | The token's employee isn't an employee of the token's company |
| `403` | `Employee deactivated` | The employee is deactivated: every shift and admin endpoint is refused, reads included (D-052) |
| `403` | `Forbidden` | An `Employee` calls an `/api/admin` endpoint; only a `CompanyAdmin` may (the `CompanyAdmin` policy, D-062). The role is read from the token (D-059) |
| `500` | `An error occurred while processing your request.` | An unexpected error. The problem carries the `traceId` to quote to support, and never the exception's details; the error is logged with that id. In Development the developer exception page shows instead |

## The shift object

Returned inside the clock state and the history.

| Property | Type | Meaning |
|----------|------|---------|
| `id` | integer | The shift's id |
| `clockInUtc` | string (UTC) | The clock-in instant, from the time provider |
| `clockInSource` | string | Which provider gave it, such as `time.now` |
| `clockOutUtc` | string (UTC) or `null` | The clock-out instant; `null` while the shift is open |
| `clockOutSource` | string or `null` | Which provider gave the clock-out, or `correction` when an admin closed a forgotten shift (D-065) |
| `durationSeconds` | integer or `null` | Clock-out minus clock-in, from the UTC instants, so a DST change can't distort it, truncated to whole seconds (the instants keep fractions of a second; D-075); `null` while open |
| `isOverdue` | boolean | The shift is open and was clocked in more than 12 hours ago (`Shifts:OverdueAfter`, D-014): probably a forgotten clock-out. Computed when read, never stored |

## The clock state

Returned by `clock-in`, `clock-out` and `current`, and inside a `409` as `state` (D-054).

| Property | Type | Meaning |
|----------|------|---------|
| `isClockedIn` | boolean | Whether the employee has an open shift after this request |
| `shift` | shift or `null` | The open shift; after a clock-out, the shift just closed; otherwise `null` |
| `timeZone` | string | The company's IANA zone, such as `Europe/Zurich` |

---

## `POST /api/auth/login`

Logs in with email and password and returns a token (D-057, D-058). No token needed. Email is unique across all companies, so it alone finds the employee and their company.

**Request:**

```json
{ "email": "anna@acme.ch", "password": "correct horse battery" }
```

The email's case doesn't matter. A password has at least 10 characters (D-063), checked when it's set.

**Responses:**

| Status | Body | When |
|--------|------|------|
| `200 OK` | `accessToken`, `tokenType` (`Bearer`), `expiresAtUtc` | The email and password match an active employee |
| `400 Bad Request` | Validation problem | `email` or `password` is missing, or `email` is longer than 256 characters, which no account can have |
| `401 Unauthorized` | Problem `Login failed`, detail "The email or password is wrong." | **Every** failure, with the same body: an unknown email, a wrong password, an employee with no password yet, or a deactivated employee (D-063). Timing can still differ for an unknown email (a known limitation) |
| `429 Too Many Requests` | Problem `Too many requests`, `Retry-After` header | More than the limit of logins for one email (by default 5 per 60 seconds, `RateLimiting:LoginPerEmail`, whatever the address and letter case), or from one client IP address (a ceiling of 100 per 60 seconds, `RateLimiting:LoginPerAddress`), D-072. Every attempt counts, right or wrong, and an unknown email is limited the same way; the password isn't checked. Wait the `Retry-After` seconds; with fixed windows it is the whole window (60 seconds), so it can overstate the wait |

`200`:

```json
{ "accessToken": "eyJhbGciOiJIUzI1NiIs...", "tokenType": "Bearer", "expiresAtUtc": "2026-12-07T15:00:00Z" }
```

---

## `GET /api/me`

The caller, with their role and the company's time zone; the UI needs both.

**Responses:**

| Status | Body | When |
|--------|------|------|
| `200 OK` | The caller | A valid token of an active employee |
| `401`, `403` | Problem | See above |

```json
{ "employeeId": 1, "email": "anna@acme.ch", "fullName": "Anna Muster", "role": "Employee", "companyId": 1, "companyName": "Acme", "timeZone": "Europe/Zurich" }
```

---

## `POST /api/shifts/clock-in`

Opens a shift for the caller at the time the provider gives now.

**Request:** no body, no parameters.

**Responses:**

| Status | Body | When |
|--------|------|------|
| `201 Created` | Clock state, `Location: /api/shifts/current` | The shift was opened, with its audit entry, in one transaction |
| `409 Conflict` | Problem `Already clocked in`, with `state` | A shift is already open, for example after a double click or from a second device (D-016). Nothing is written. Among parallel requests exactly one gets `201` |
| `503 Service Unavailable` | Problem `Time service unavailable` | No time provider gave a valid answer (D-013), **or** the provider's time isn't after the employee's last clock-out, which would overlap the shifts (detail: "…returned a time that isn't after the last recorded one…", D-051). Nothing was written; try again |
| `429 Too Many Requests` | Problem `Too many requests`, `Retry-After` header | More than the limit of clock-ins and clock-outs by this employee in the window (D-072; by default 10 per 60 seconds, `RateLimiting:Clock`), counted per employee, never across employees or companies. Nothing was written and the provider wasn't called; wait the `Retry-After` seconds; with fixed windows it is the whole window (60 seconds), so it can overstate the wait |
| `401`, `403` | Problem | See above |

`201`:

```json
{
  "isClockedIn": true,
  "shift": {
    "id": 2,
    "clockInUtc": "2026-12-14T06:00:00Z",
    "clockInSource": "time.now",
    "clockOutUtc": null,
    "clockOutSource": null,
    "durationSeconds": null,
    "isOverdue": false
  },
  "timeZone": "Europe/Zurich"
}
```

`409`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "Already clocked in",
  "status": 409,
  "detail": "A shift is already open.",
  "state": { "isClockedIn": true, "shift": { "id": 2, "clockInUtc": "2026-12-14T06:00:00Z", "...": "..." }, "timeZone": "Europe/Zurich" },
  "traceId": "00-ef74bfb21c3eac2c159b03699eebd9bd-726a3841e076f89e-00"
}
```

`503`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.6.4",
  "title": "Time service unavailable",
  "status": 503,
  "detail": "The time service didn't answer, so nothing was recorded. Try again.",
  "traceId": "00-45ec8971b1624823dbd7b9718c19466e-981e2efc5ace5d4a-00"
}
```

---

## `POST /api/shifts/clock-out`

Closes the caller's open shift at the time the provider gives now.

**Request:** no body, no parameters.

**Responses:**

| Status | Body | When |
|--------|------|------|
| `200 OK` | Clock state: `isClockedIn: false`, with the closed shift and its `durationSeconds` | The shift was closed, with its audit entry, in one save |
| `409 Conflict` | Problem `Not clocked in`, with `state` | There is no open shift, for example after a double click; among parallel requests exactly one gets `200` (D-016). `state` is the real state after the refusal: if another device clocked in meanwhile, it shows that new open shift |
| `503 Service Unavailable` | Problem `Time service unavailable` | No provider answered, **or** the provider's time isn't after the clock-in (detail: "…returned a time that isn't after the last recorded one…", D-051). Nothing was written; the shift stays open; try again |
| `429 Too Many Requests` | Problem `Too many requests`, `Retry-After` header | More than the limit of clock-ins and clock-outs by this employee in the window (D-072; by default 10 per 60 seconds, `RateLimiting:Clock`), counted per employee, never across employees or companies. Nothing was written and the provider wasn't called; wait the `Retry-After` seconds; with fixed windows it is the whole window (60 seconds), so it can overstate the wait |
| `401`, `403` | Problem | See above |

`200`:

```json
{
  "isClockedIn": false,
  "shift": {
    "id": 2,
    "clockInUtc": "2026-12-14T06:00:00Z",
    "clockInSource": "time.now",
    "clockOutUtc": "2026-12-14T14:00:00Z",
    "clockOutSource": "time.now",
    "durationSeconds": 28800,
    "isOverdue": false
  },
  "timeZone": "Europe/Zurich"
}
```

`409`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "Not clocked in",
  "status": 409,
  "detail": "There is no open shift to clock out of.",
  "state": { "isClockedIn": false, "shift": null, "timeZone": "Europe/Zurich" },
  "traceId": "00-ea127f4ac55b988ed1da36fcab0288d4-af6591d2ee2b3c83-00"
}
```

---

## `GET /api/shifts/current`

The caller's clock state, which drives the UI's single button (D-016, D-054). Not being clocked in is a normal state, not an error.

**Request:** no parameters.

**Responses:**

| Status | Body | When |
|--------|------|------|
| `200 OK` | Clock state | Always, for an active employee |
| `401`, `403` | Problem | See above |

Not clocked in:

```json
{ "isClockedIn": false, "shift": null, "timeZone": "Europe/Zurich" }
```

Clocked in: as the `201` of `clock-in`, with `isOverdue: true` once the shift has been open for more than 12 hours.

---

## `GET /api/shifts`

The caller's shifts, newest first (by clock-in), one page at a time (D-053).

**Query parameters:**

| Name | Default | Rules |
|------|---------|-------|
| `page` | `1` | 1 to 21,474,836 (so the offset can't overflow). A page past the end returns no items, with the real `totalCount` |
| `pageSize` | `50` | 1 to 100 |

**Responses:**

| Status | Body | When |
|--------|------|------|
| `200 OK` | Page | Always, for valid parameters and an active employee |
| `400 Bad Request` | Validation problem with `errors` per parameter | `page` or `pageSize` out of range |
| `400 Bad Request` | Problem `Bad Request`, no `errors` | `page` or `pageSize` isn't an integer (the framework refuses it before the endpoint runs) |
| `401`, `403` | Problem | See above |

`200` (`GET /api/shifts?pageSize=2`):

```json
{
  "items": [
    { "id": 2, "clockInUtc": "2026-12-14T06:00:00Z", "clockInSource": "time.now", "clockOutUtc": "2026-12-14T14:00:00Z", "clockOutSource": "time.now", "durationSeconds": 28800, "isOverdue": false },
    { "id": 1, "clockInUtc": "2026-12-07T06:00:00Z", "clockInSource": "time.now", "clockOutUtc": "2026-12-07T14:00:00Z", "clockOutSource": "time.now", "durationSeconds": 28800, "isOverdue": false }
  ],
  "page": 1,
  "pageSize": 2,
  "totalCount": 2,
  "timeZone": "Europe/Zurich"
}
```

`400` (`GET /api/shifts?page=0&pageSize=500`):

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "page": ["page must be between 1 and 21474836."],
    "pageSize": ["pageSize must be between 1 and 100."]
  },
  "traceId": "00-c9faef9af133d9879a8126f50327c233-8fe071f26dd6524f-00"
}
```

---

## Admin endpoints

For the company admin (role `CompanyAdmin`, D-062), all under `/api/admin` and behind the `CompanyAdmin` policy. An admin is also an employee, so they clock with the shift endpoints like anyone else. Every admin endpoint sees only the caller's company.

### The admin shift object

| Property | Type | Meaning |
|----------|------|---------|
| `employeeId` | integer | Whose shift it is |
| `employeeName` | string | Their full name |
| `shift` | shift | The shift, as above, `isOverdue` included |

### The employee object

| Property | Type | Meaning |
|----------|------|---------|
| `id` | integer | The employee's id |
| `email` | string | Lower case; unique across all companies (D-058) |
| `fullName` | string | |
| `role` | string | `Employee` or `CompanyAdmin` |
| `isActive` | boolean | `false` once deactivated; a deactivated employee can't log in or use any endpoint (D-052) |
| `hasPassword` | boolean | Whether they can log in. The hash itself never leaves the server |

---

## `GET /api/admin/shifts`

The company's shifts, every employee's, newest first (by clock-in), one page at a time.

**Query parameters:** `page` and `pageSize`, with the same defaults and rules as `GET /api/shifts`; `employeeId` (optional) for one employee's shifts. An `employeeId` of another company returns no items.

**Responses:**

| Status | Body | When |
|--------|------|------|
| `200 OK` | Page: `items` (admin shift objects), `page`, `pageSize`, `totalCount`, `timeZone` | Always, for valid parameters |
| `400 Bad Request` | Validation problem | `page` or `pageSize` out of range, as in `GET /api/shifts` |
| `401`, `403` | Problem | See above |

```json
{
  "items": [
    { "employeeId": 3, "employeeName": "Ben Keller", "shift": { "id": 7, "clockInUtc": "2026-12-14T06:00:00Z", "clockInSource": "time.now", "clockOutUtc": null, "clockOutSource": null, "durationSeconds": null, "isOverdue": true } }
  ],
  "page": 1,
  "pageSize": 50,
  "totalCount": 1,
  "timeZone": "Europe/Zurich"
}
```

---

## `GET /api/admin/shifts/overdue`

The open shifts clocked in more than 12 hours ago (`Shifts:OverdueAfter`, D-014): probably forgotten clock-outs, for the admin to follow up. Oldest first. Not paged: an employee has at most one open shift, so the list is at most one row per employee. "Overdue" is computed from the server clock when read; it's a flag, not a record time.

**Responses:**

| Status | Body | When |
|--------|------|------|
| `200 OK` | `items` (admin shift objects, each with `isOverdue: true`), `timeZone` | Always; an empty `items` when nothing is overdue |
| `401`, `403` | Problem | See above |

---

## `POST /api/admin/shifts/{id}/close`

Closes a forgotten open shift at the time the admin states (D-015, D-065): the one clock-out time that doesn't come from the time provider. The shift's `clockOutSource` becomes `correction`, and a `Corrected` audit entry keeps the admin, the reason, and the shift before and after. The employee may be deactivated.

**Request:**

```json
{ "clockOutUtc": "2026-12-14T17:30:00Z", "reason": "Forgot to clock out; left at 18:30, confirmed by phone" }
```

`clockOutUtc` must be UTC with a `Z`. `reason` is required, at most 500 characters.

**Responses:**

| Status | Body | When |
|--------|------|------|
| `200 OK` | The admin shift object, closed, with `clockOutSource: "correction"` | Closed |
| `400 Bad Request` | Validation problem with `errors` per field | `clockOutUtc` missing or not UTC (no `Z`, or an offset); `reason` missing, blank or too long |
| `400 Bad Request` | Problem `Bad Request`, no `errors` | `clockOutUtc` isn't a date at all (the framework refuses the body before the endpoint runs) |
| `400 Bad Request` | Problem `Invalid clock-out time` | The time isn't after the clock-in, or isn't at least a minute before now (by the server clock; the margin keeps the employee's next clock-in from overlapping it, D-051) |
| `404 Not Found` | Problem `Not found` | No such shift in this company, including another company's shift |
| `409 Conflict` | Problem `Shift already closed` | The shift is closed, by the employee or an earlier correction. A closed shift is never edited |
| `401`, `403` | Problem | See above; an `Employee` can't correct, not even their own shift |

Nothing is written on any refusal.

---

## `GET /api/admin/employees`

The company's employees, active and deactivated, by name.

**Responses:**

| Status | Body | When |
|--------|------|------|
| `200 OK` | An array of employee objects | Always |
| `401`, `403` | Problem | See above |

---

## `POST /api/admin/employees`

Creates an employee in the caller's company with an initial password, which the admin passes on (D-062). There is no self-registration and no password change yet.

**Request:**

```json
{ "email": "ben@acme.ch", "fullName": "Ben Keller", "role": "Employee", "password": "initial password 1" }
```

**Responses:**

| Status | Body | When |
|--------|------|------|
| `201 Created` | The employee object (no `Location`: there is no endpoint for one employee) | Created; they can log in at once |
| `400 Bad Request` | Validation problem with `errors` per field | `email` missing, too long, or not one `@` with text on both sides and no spaces (surrounding spaces are trimmed); `fullName` missing or over 200 characters; `role` missing; `password` under 10 characters (D-063) |
| `400 Bad Request` | Problem `Bad Request`, no `errors` | `role` isn't `Employee` or `CompanyAdmin` (the framework refuses the body before the endpoint runs) |
| `409 Conflict` | Problem `Email in use` | An employee already has this email, in this or **another** company (D-058). The problem doesn't say which company |
| `401`, `403` | Problem | See above |

---

## `POST /api/admin/employees/{id}/deactivate`

Deactivates an employee of the caller's company (D-052). Their shifts stay; an open shift stays open for a correction. Doing it twice is fine. An admin may deactivate themselves (D-062), and is refused from then on, but the company's last active admin can't be deactivated.

**Request:** no body.

**Responses:**

| Status | Body | When |
|--------|------|------|
| `200 OK` | The employee object, `isActive: false` | Deactivated |
| `409 Conflict` | Problem `Last active admin` | The employee is the company's only active `CompanyAdmin`; create another admin first (D-062) |
| `404 Not Found` | Problem `Not found` | No such employee in this company, including another company's employee |
| `401`, `403` | Problem | See above |

---

## `POST /api/admin/employees/{id}/reactivate`

Reactivates a deactivated employee of the caller's company (D-071): they can log in and clock again, with the same role and password. Doing it for an active employee is fine and changes nothing.

**Request:** no body.

**Responses:**

| Status | Body | When |
|--------|------|------|
| `200 OK` | The employee object, `isActive: true` | Reactivated, or already active |
| `404 Not Found` | Problem `Not found` | No such employee in this company, including another company's employee |
| `401`, `403` | Problem | See above |

---

## `GET /api/admin/employees/{id}/shifts`

One employee's shifts and total time for one month (D-069), for the admin's employee window. Computed on the server in the company's zone:

- A shift belongs to the month of its **clock-in, in the company's zone**. A shift clocked in at 00:30 on 1 November in Zurich is a November shift, though its UTC instant is still in October; a night shift that starts on the last evening counts entirely in that month.
- `totalSeconds` adds the **closed** shifts' `durationSeconds`, from their UTC instants (D-017), so a month with a DST change totals the real hours. It is exactly the sum of the listed rows, each already truncated to whole seconds, so an admin adding up the rows gets the same total (D-075). An open shift is listed but not counted (`openShifts` says how many).
- `months` offers the months from the employee's first shift to the current month, newest first; only the current month if they have no shift yet. "Current" is the server clock's month in the company's zone: a range check, not a record time. A deactivated employee keeps their months.

**Query parameters:** `month` (optional), `YYYY-MM`. Defaults to the current month. Not paged: one employee's month is a few dozen shifts at most.

**Responses:**

| Status | Body | When |
|--------|------|------|
| `200 OK` | The month, below | The employee is in the caller's company and the month is in `months` |
| `400 Bad Request` | Validation problem with `errors.month` | `month` isn't `YYYY-MM` |
| `400 Bad Request` | Problem `Month out of range` | `month` is before the first shift's month or after the current month |
| `404 Not Found` | Problem `Not found` | No such employee in this company, including another company's employee |
| `401`, `403` | Problem | See above; an `Employee` can't read a month, not even their own |

`200` (`GET /api/admin/employees/3/shifts?month=2026-11`):

```json
{
  "employeeId": 3,
  "employeeName": "Ben Keller",
  "isActive": true,
  "month": "2026-11",
  "months": ["2026-12", "2026-11", "2026-10"],
  "shifts": [
    { "id": 8, "clockInUtc": "2026-10-31T23:30:00Z", "clockInSource": "time.now", "clockOutUtc": "2026-11-01T00:30:00Z", "clockOutSource": "time.now", "durationSeconds": 3600, "isOverdue": false },
    { "id": 9, "clockInUtc": "2026-11-30T22:30:00Z", "clockInSource": "time.now", "clockOutUtc": "2026-12-01T00:30:00Z", "clockOutSource": "time.now", "durationSeconds": 7200, "isOverdue": false }
  ],
  "totalSeconds": 10800,
  "openShifts": 0,
  "timeZone": "Europe/Zurich"
}
```

---

## `GET /health`

Not part of the shift API and needs no caller. Plain text: `Healthy` (`200`); `Degraded` (`200`) when the time provider's last call failed, so clocking is rejected until it's back (D-039); `Unhealthy` (`503`) when the database can't be reached.
