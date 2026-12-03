# Data Model

Status: **proposed** — initial schema, to be finalized with the first migration.

## Entities

```mermaid
erDiagram
    Company ||--o{ Employee : employs
    Employee ||--o{ Shift : works
    Shift ||--o{ ShiftAuditEntry : "history of"

    Company {
        guid Id PK
        string Name
        string TimeZone "IANA name, e.g. Europe/Zurich"
        datetime2 CreatedAtUtc
    }
    Employee {
        guid Id PK
        guid CompanyId FK
        string Email "unique per company"
        string FullName
        string Role "CompanyAdmin | Employee"
        bool IsActive
    }
    Shift {
        guid Id PK
        guid CompanyId FK
        guid EmployeeId FK
        datetime2 ClockInUtc "UTC instant, from external API"
        string ClockInSource "time provider id"
        datetime2 ClockOutUtc "nullable"
        string ClockOutSource "nullable"
        rowversion RowVersion
    }
    ShiftAuditEntry {
        guid Id PK
        guid CompanyId FK
        guid ShiftId FK
        string Action "ClockIn | ClockOut | Corrected"
        guid ActorEmployeeId
        string Before "json"
        string After "json"
        datetime2 AtUtc
    }
```

## Constraints & indexes

| Table | Constraint / Index | Purpose |
|-------|--------------------|---------|
| Employee | Unique `(CompanyId, Email)` | Same email can exist in different tenants |
| Shift | Filtered unique `(EmployeeId) WHERE ClockOutUtc IS NULL` | At most one open shift per employee, enforced by DB under concurrency |
| Shift | Check `ClockOutUtc > ClockInUtc` | No zero or negative shifts |
| Shift | Index `(CompanyId, EmployeeId, ClockInUtc)` | Shift history / payroll export queries |
| Shift | `rowversion` | Optimistic concurrency on updates |
| All tenant tables | `CompanyId` + EF global query filter | Tenant isolation |

## Data rules

- **Clock timestamps come only from the external time API.** The server and client clocks are never used for these fields.
- Shifts are **not hard-deleted**. Corrections create audit entries (payroll data must be traceable).
- Swiss labour law (ArGV 1, Art. 73) requires working-time records to be kept for **5 years**. This is documented as a retention requirement.
- Personal data is subject to the Swiss revised FADP (nDSG). Hosting region and data-residency concerns are noted for the production chapter.

## Edge cases the model must support

- Clock in while a shift is already open, or clock out with no open shift.
- Two concurrent clock-in requests (double click, two devices).
- Shift crossing midnight or a DST change (last Sunday of March / October).
- Forgotten clock-out (very long open shift). It's flagged for the company admin (`CompanyAdmin`). Fixing it through an API is out of scope for now.
- External time API down, slow, or returning an unexpected value. We fail over to the second provider, and reject the action if both fail.
- Employee deactivated while a shift is open.
