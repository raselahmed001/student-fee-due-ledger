# Student Fee & Due Ledger

A no-login cashier/admin ledger for managing branches, course programs, student admissions, immutable payments and reversals, receipts, and daily collection reports.

## Architecture

The backend follows Clean Architecture dependency direction: `Domain` contains entities and business rules. `Application` contains the use cases (catalog, student, payment and report services), request validation, DTOs, and the interfaces they need: `ILedgerStore` and `ICatalogCache`. `Infrastructure` implements those with EF Core/PostgreSQL and Redis. `Api` is the HTTP and composition layer. Domain has no project dependencies; Application depends only on Domain; Infrastructure depends on Application and Domain.

API resources are implemented as separate MVC controllers. Domain entities, API request/response records, and EF Core table configurations each have separate files. The database table names and migration behavior are unchanged.

The React frontend separates reusable UI (`src/components`), screen-level pages (`src/pages`), reusable form behavior (`src/hooks`), application services (`src/services`), domain models/rules (`src/domain`), and the HTTP adapter (`src/infrastructure`). `presentation/App.tsx` composes the pages and shared layout; `main.tsx` composes the ledger service with its HTTP gateway.

```text
backend/
  src/
    StudentFeeLedger.Api/
      Controllers/
      Middleware/
    StudentFeeLedger.Application/
      Abstractions/              # what the use cases need from persistence and cache
      Contracts/                 # one request/response record per file
      Services/                  # use cases and validation
    StudentFeeLedger.Domain/
      Entities/                  # one entity per file
      Rules/
    StudentFeeLedger.Infrastructure/
      Persistence/
        Configurations/          # one EF Core table configuration per file
        Migrations/
      Caching/
  tests/
frontend/src/
  components/                   # Shared controls, sidebar, notifications and student details
  hooks/                        # Shared form submission and validation state
  pages/                        # Student list, admission, setup and collection screens
  services/                     # Ledger use cases, gateway contract and typed validation errors
  domain/                       # Frontend models and fee-allocation rules
  infrastructure/http/          # HTTP client and API gateway adapter
  types/                        # Shared UI types
  utils/                        # Date and currency formatting
  presentation/
```

## Run the complete app (Docker)

Requirements: Docker Desktop with Docker Compose.

```powershell
docker compose up --build
```

- Web UI: <http://localhost:5173>
- API: <http://localhost:8080>
- API documentation: <http://localhost:8080/swagger>
- API health: <http://localhost:8080/health>

The API applies EF Core migrations when it starts. PostgreSQL data is kept in the `postgres_data` Docker volume; Redis is used only for short-lived catalog caching; the API keeps working from PostgreSQL if Redis is unavailable.

To stop the app, press `Ctrl+C`, then run `docker compose down`. To also erase the local sample database, run `docker compose down -v`.

## Run services on the host

Start only PostgreSQL and Redis:

```powershell
docker compose up -d postgres redis
```

In one PowerShell window:

```powershell
$env:ConnectionStrings__Postgres = "Host=localhost;Port=5432;Database=student_fee_ledger;Username=postgres;Password=postgres"
$env:Redis__ConnectionString = "localhost:6379"
dotnet run --project backend\src\StudentFeeLedger.Api
```

The API listens on `http://localhost:8080`. In another PowerShell window:

```powershell
Set-Location frontend
Copy-Item .env.example .env.local
npm ci
npm run dev
```

Open <http://localhost:5173>. Change `VITE_API_BASE_URL` in `frontend\.env.local` when the API runs at another URL. The API's PostgreSQL and Redis addresses are configurable through `ConnectionStrings__Postgres` and `Redis__ConnectionString`.

## Tests and builds

From the repository root:

```powershell
dotnet test StudentFeeLedger.sln
dotnet build StudentFeeLedger.sln
Set-Location frontend
npm ci
npm run build
```

The focused .NET tests cover half-up discount rounding, exact discount allocation across courses, receipt formatting/limits, Bangladesh-day UTC boundaries, and request validation. Those need no database.

The payment use cases also have unit tests with a substituted store (NSubstitute). GitHub Actions ([ci.yml](.github/workflows/ci.yml)) runs all tests, including the PostgreSQL ones, and the frontend lint and build on every push.

Six further tests check behaviour against a real PostgreSQL server: parallel payments against one due, gapless receipts when some payments fail, single reversal, reversal reporting day, fee snapshots, and the due report. They are skipped unless `TEST_POSTGRES` is set. Each run creates a temporary database and drops it afterwards:

```powershell
docker compose up -d postgres
$env:TEST_POSTGRES = "Host=localhost;Port=5432;Username=postgres;Password=postgres"
dotnet test StudentFeeLedger.sln
```

To add or apply database migrations, use the included local EF tool:

```powershell
dotnet tool restore
dotnet ef migrations add MigrationName --project backend\src\StudentFeeLedger.Infrastructure --startup-project backend\src\StudentFeeLedger.Api --output-dir Persistence\Migrations
```

## Load test

[scripts/load-test.mjs](scripts/load-test.mjs) sends concurrent payments to a running API, then checks that no student paid more than their due and that receipt numbers have no gaps or duplicates. It needs Node 18+. It leaves test data behind and uses one of the 99 branch codes per run, so use a disposable database.

```powershell
docker compose up -d --build
$env:PAYMENTS = "2000"; $env:CONCURRENCY = "300"
node scripts\load-test.mjs
```

Results from 7 December 2026 on a laptop (Intel i5-6300U, 4 logical processors, 16 GB), with Release API builds on the host and PostgreSQL 16 and Redis 7 in Docker. All instances and the load generator shared that machine. 2,000 payments, 300 in flight, 100 students, one branch; half the payments exceed the due by design.

| API instances | Accepted (201) | Refused (422) | Other | Requests/s | p50 | p95 | p99 |
|---|---|---|---|---|---|---|---|
| 1 | 1000 | 1000 | 0 | 71 | 4.6 s | 7.9 s | 11.0 s |
| 2 | 1000 | 1000 | 0 | 69 | 3.8 s | 9.9 s | 14.1 s |

Both runs passed the ledger checks. A second instance did not raise throughput: payments at one branch are serialized on the branch row to keep receipt numbers gapless, and everything shared one machine. The high latencies are queueing time with 300 requests in flight.

## Main screens

- **Setup:** create branches and programs with courses; change a course's current fee.
- **Admission:** select a branch, program, one or more courses, and a discount; inspect the saved course-wise fee snapshot.
- **Student list/details:** search by name or mobile, see payable/paid/due, take payments, and reverse a payment with a required reason.
- **Daily collection:** select the cashier branch and Bangladesh date to see payment and reversal entries and the net collection.
- **Due report:** payable, paid and due of the students enrolled at the selected branch, by program.

All dates shown by the UI use `Asia/Dhaka`. A cashier selects the collecting branch in the header; the enrollment branch is saved separately.

## API

| Method | Path | Purpose |
|---|---|---|
| POST / GET | `/branches` | Create/list branches |
| POST / GET | `/programs` | Create/list programs with courses and current fees |
| PATCH | `/courses/{courseId}` | Change a course's current fee |
| POST / GET | `/students` | Enroll/list students; list accepts `?q=name-or-mobile` |
| GET | `/students/{studentId}` | Student account, course snapshots, payments and reversals |
| POST | `/students/{studentId}/payments` | Record a payment and return its receipt |
| POST | `/payments/{paymentId}/reversal` | Append a reversal with a reason |
| GET | `/branches/{branchId}/collections?date=YYYY-MM-DD` | Daily branch report in `Asia/Dhaka` |
| GET | `/branches/{branchId}/due-report` | Outstanding fees of students enrolled at the branch, by program |

Request validation runs on the server in the Application layer; forms use `noValidate` so browser-native validation does not prevent server field errors from appearing below the relevant inputs. Invalid names, course lists, missing or negative fees, discounts, payment amounts/times, and reversal reasons return a validation problem response.

Field-specific validation responses are displayed below their corresponding form controls. Every error also appears as a toast. Toasts close by themselves (errors after 7 seconds), pause while hovered, and can be dismissed. The UI uses a sidebar on desktop and a drawer on mobile. Financial records have no delete action; payment corrections use the auditable reversal flow.

The API request examples are in `backend\src\StudentFeeLedger.Api\StudentFeeLedger.http`.

Example request bodies:

```json
{ "name": "Dhanmondi" }
```

```json
{
  "name": "Web Development - Spring 2027",
  "courses": [
    { "name": "Frontend", "fee": 12000 },
    { "name": "Backend", "fee": 18000 }
  ]
}
```

```json
{
  "name": "A student",
  "mobile": "01700000000",
  "branchId": "00000000-0000-0000-0000-000000000001",
  "programId": "00000000-0000-0000-0000-000000000002",
  "courseIds": ["00000000-0000-0000-0000-000000000003"],
  "discountPercent": 15
}
```

```json
{ "branchId": "00000000-0000-0000-0000-000000000001", "amount": 5000, "receivedAt": null }
```

```json
{ "reason": "Payment amount entered incorrectly" }
```

`receivedAt` is optional; when supplied it must be an ISO-8601 timestamp with an offset and cannot be in the future. Omitting it records the current instant.

## Environment variables

| Variable | Default | Description |
|---|---|---|
| `ConnectionStrings__Postgres` | local PostgreSQL connection | PostgreSQL connection string |
| `Redis__ConnectionString` | `localhost:6379` | Redis connection string |
| `ASPNETCORE_URLS` | `http://localhost:8080` | API listen address |
| `FrontendOrigin` | `http://localhost:5173` | Allowed browser origin |
| `VITE_API_BASE_URL` | `http://localhost:8080` | API URL embedded in the frontend build |

## Operational notes

This is a take-home/demo application. The brief explicitly omits login; therefore, it does not implement authentication or authorization. Do not expose it publicly or use it for real student/payment data without adding identity, role-based access, secure deployment configuration, backups, audit/retention policy, and operational monitoring.
