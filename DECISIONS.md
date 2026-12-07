# Decisions and trade-offs

## Domain and money

- All fees and payment amounts use integer taka. Negative course fees and non-positive payments are rejected.
- Enrollment stores each selected course's name and fee as a student-course snapshot. Later catalog fee edits cannot alter an existing account.
- The total discount is rounded once using midpoint-away-from-zero, as required. To show a consistent discount beside each course, that integer discount is allocated proportionally by largest remainder; ties use the stable course-ID query order. The per-course discounts always add up to the exact total discount.
- Course/program names and student contact data are trimmed and length-limited. Mobile numbers are stored as entered (after trimming); normalization and country-specific validation are outside the brief.

## Concurrency, receipts, and audit

- Payment and reversal operations start a PostgreSQL transaction and lock the student's row with `SELECT ... FOR UPDATE`. That lock is shared across application instances, serializes account changes for one student, and makes the due check atomic.
- The branch row is also locked while a receipt is allocated. A branch stores the next sequence; increment and payment insert commit together. A rollback restores both, so failed database operations do not consume receipt numbers. The receipt is `BBSSSSSSSS`: a two-digit branch code and an eight-digit, branch-local sequence; a unique database constraint is a final guard.
- Branch codes are PostgreSQL-generated and constrained to `01`–`99`; receipt sequences run from `00000001` to `99999999`. This keeps receipts exactly ten digits and makes their branch recognizable. A deployment needing more than 99 branches or 99,999,999 receipts per branch should move to a formally allocated receipt format before reaching the limit.
- Payments are append-only in the API. Reversals are separate rows with a unique payment constraint, reason, and reversal timestamp; a receipt is never reused. Each transaction operates on the student lock, so payment and reversal of one student's account cannot race.
- The collecting branch is chosen at payment time and can differ from the student's enrollment branch. Collection reports group payments by `receivedAt` and reversals by `reversedAt`, using fixed UTC+06:00 boundaries for `Asia/Dhaka`.

## Cache and deployment

- Redis caches only the read-only branch/program catalog for two minutes. These lists are small and read frequently, while balances, due checks, payments, reversals, and reports always come from PostgreSQL. Catalog writes invalidate the relevant key before mutating PostgreSQL so a Redis failure cannot turn a committed catalog write into an error response. A concurrent cache miss during a catalog write can briefly cache the previous view; the TTL bounds that window.
- PostgreSQL migrations run at API startup for convenient local evaluation. In a production deployment, schema changes should be applied as a controlled deployment step rather than concurrently by every application instance.
- No login is implemented because the brief explicitly says login is not required. The UI's branch selector is not an authorization boundary.
- The API keeps simple list endpoints without pagination because the assignment is scoped to a take-home demo. Production would paginate/search through indexed queries and apply rate limits and authorization.

## Production follow-up

Add authentication and cashier/admin permissions, idempotency keys for retry-safe payment requests, a durable outbox for external receipt delivery, receipt-number capacity planning, paginated endpoints, structured audit retention, migration orchestration, secrets management, database/Redis TLS, backups, metrics, tracing, and deployment/load tests. A real finance workflow should also confirm the policy for voided receipts and cash reconciliation with business stakeholders.
