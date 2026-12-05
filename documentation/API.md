# API

The HTTP endpoints, one section each. The clock endpoints were built in milestone 4, login in milestone 5; login changed only how the caller is identified, not the clock endpoints. The flow behind them is in [ARCHITECTURE.md](ARCHITECTURE.md#clock-in--out-flow), and the decisions are in [DECISIONS.md](../DECISIONS.md).

## Conventions

- **Base paths:** `/api/auth` and `/api/me` for login and the caller, `/api/shifts` for the caller's shifts. JSON, camelCase property names, enums by name (`"CompanyAdmin"`).
- **Times:** every instant is UTC, ISO 8601 with `Z` (D-017). Each response carries the company's `timeZone` (IANA), which the UI uses to show local times.
- **No client times:** no endpoint accepts a time. Clock-in and clock-out times come only from the external time provider, for the company's zone (the time rule, D-031).
- **The caller:** every endpoint acts on the calling employee's own data, in the caller's company. The employee and the company come from the authenticated identity, never from the body, route or query string.
- **Errors:** `application/problem+json` (`ProblemDetails`, RFC 9457), with `type`, `title`, `status`, usually `detail`, and a `traceId` for the logs.

## Authentication

Log in with `POST /api/auth/login` (below) and send the token on every other request:

```
Authorization: Bearer <accessToken>
```

The token is a JWT signed with HS256, valid for 8 hours (`Jwt:Lifetime`), with no refresh: when it expires, log in again (D-059). It carries the caller's `company_id`, `employee_id` and `role`; the tenant comes only from it. A missing, expired, wrongly signed or altered token gets `401`.

*Until milestone 5's step 3:* in Development and Testing, a request without a bearer token may still name the caller with milestone 4's stand-in headers `X-Company-Id` and `X-Employee-Id` (D-050). Step 3 removes them (D-064).

## Status codes used by every endpoint

| Status | `title` | When |
|--------|---------|------|
| `401` | `Unauthorized` | No valid token |
| `401` | `Unknown caller` | The token's employee isn't an employee of the token's company |
| `403` | `Employee deactivated` | The employee is deactivated: every shift endpoint is refused, reads included (D-052) |

## The shift object

Returned inside the clock state and the history.

| Property | Type | Meaning |
|----------|------|---------|
| `id` | integer | The shift's id |
| `clockInUtc` | string (UTC) | The clock-in instant, from the time provider |
| `clockInSource` | string | Which provider gave it, such as `time.now` |
| `clockOutUtc` | string (UTC) or `null` | The clock-out instant; `null` while the shift is open |
| `clockOutSource` | string or `null` | Which provider gave the clock-out |
| `durationSeconds` | integer or `null` | Clock-out minus clock-in, from the UTC instants, so a DST change can't distort it; `null` while open |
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
| `400 Bad Request` | Validation problem | `email` or `password` is missing |
| `401 Unauthorized` | Problem `Login failed`, detail "The email or password is wrong." | **Every** failure, with the same body: an unknown email, a wrong password, an employee with no password yet, or a deactivated employee (D-063). Timing can still differ for an unknown email (a known limitation) |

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
| `409 Conflict` | Problem `Not clocked in`, with `state` | There is no open shift, for example after a double click; among parallel requests exactly one gets `200` (D-016) |
| `503 Service Unavailable` | Problem `Time service unavailable` | No provider answered, **or** the provider's time isn't after the clock-in (detail: "…returned a time that isn't after the last recorded one…", D-051). Nothing was written; the shift stays open; try again |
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

## `GET /health`

Not part of the shift API and needs no caller. Plain text: `Healthy` (`200`); `Degraded` (`200`) when the time provider's last call failed, so clocking is rejected until it's back (D-039); `Unhealthy` (`503`) when the database can't be reached.
