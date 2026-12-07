# Decisions and trade-offs

## Domain and money

- All fees and payment amounts use integer taka. Negative course fees and non-positive payments are rejected.
- Enrollment stores each selected course's name and fee as a student-course snapshot. Later catalog fee edits cannot alter an existing account.
- The total discount is rounded once using midpoint-away-from-zero, as required. To show a consistent discount beside each course, that integer discount is allocated proportionally by largest remainder; ties use the stable course-ID query order. The per-course discounts always add up to the exact total discount.
- Course/program names and student contact data are trimmed and length-limited. Mobile numbers are stored as entered (after trimming); normalization and country-specific validation are outside the brief.

## Concurrency, receipts, and audit

- Payment and reversal operations start a PostgreSQL transaction and lock the student's row with `SELECT ... FOR UPDATE`. That lock is shared across application instances, serializes account changes for one student, and makes the due check atomic.
- The branch row is also locked while a receipt is allocated. A branch stores the next sequence; increment and payment insert commit together. A rollback restores both, so failed database operations do not consume receipt numbers. The receipt is `BBSSSSSSSS`: a two-digit branch code and an eight-digit, branch-local sequence; a unique database constraint is a final guard. The cost is that payments at one branch commit one at a time; the load test in the README measures this.
- Branch codes are PostgreSQL-generated and constrained to `01`–`99`; receipt sequences run from `00000001` to `99999999`. This keeps receipts exactly ten digits and makes their branch recognizable. A deployment needing more than 99 branches or 99,999,999 receipts per branch should move to a formally allocated receipt format before reaching the limit.
- Payments are append-only in the API. Reversals are separate rows with a unique payment constraint, reason, and reversal timestamp; a receipt is never reused. Each transaction operates on the student lock, so payment and reversal of one student's account cannot race.
- The collecting branch is chosen at payment time and can differ from the student's enrollment branch. Collection reports group payments by `receivedAt` and reversals by `reversedAt`, using fixed UTC+06:00 boundaries for `Asia/Dhaka`.

## Input and UI

- Invalid input, including values that cannot be parsed (such as a fractional taka amount), returns `422` with a Bangla message per field.
- The UI ignores a repeated submission while the same action is still running. This does not cover a retry after a lost network response; idempotency keys would be needed for that.
- A past `receivedAt` is accepted, as the brief only forbids future times. A back-dated payment therefore changes that earlier day's collection report.

## Branch due report

- `GET /branches/{branchId}/due-report` returns branch totals and one row per program, largest due first. "Enrolled at a branch" means the enrollment branch; payments those students made at other branches still reduce their due.
- It reads from PostgreSQL in a single query and is not cached, so it is never stale. Totals are 64-bit because they add many accounts. Production would aggregate in the database instead of loading one row per student.

## Cache and deployment

- Redis caches only the read-only branch/program catalog for two minutes. These lists are small and read frequently, while balances, due checks, payments, reversals, and reports always come from PostgreSQL. Catalog writes invalidate the relevant key after the PostgreSQL commit. Redis is optional at runtime: a failed read falls back to PostgreSQL, and a failed write or invalidation is logged without failing the request. A concurrent cache miss during a catalog write, or an invalidation lost during a Redis outage, can leave the previous view cached; the two-minute TTL bounds that window.
- Each API instance opens at most 30 PostgreSQL connections and lets further requests wait up to 60 seconds. With PostgreSQL's default limit of 100 connections, Npgsql's default pool of 100 caused `too many clients` errors with two instances under load. Setting `Maximum Pool Size` in the connection string overrides this; instances × pool size must stay below the server limit, so beyond three instances lower the pool or add a connection pooler.
- PostgreSQL migrations run at API startup for convenient local evaluation, guarded by an advisory lock so that instances starting together do not migrate concurrently. In a production deployment, schema changes should still be a controlled deployment step.
- No login is implemented because the brief explicitly says login is not required. The UI's branch selector is not an authorization boundary.
- The API keeps simple list endpoints without pagination because the assignment is scoped to a take-home demo. Production would paginate/search through indexed queries and apply rate limits and authorization.

## Production follow-up

Add authentication and cashier/admin permissions, idempotency keys for retry-safe payment requests, a durable outbox for external receipt delivery, receipt-number capacity planning, paginated endpoints, structured audit retention, migration orchestration, secrets management, database/Redis TLS, backups, metrics, tracing, and deployment/load tests. A real finance workflow should also confirm the policy for voided receipts and cash reconciliation with business stakeholders.
