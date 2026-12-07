# AI usage

- **Tool:** Copilot SDK in VS Code, used to scaffold and implement the .NET API, React screens, documentation, and focused tests.
- **Review:** Build and test runs caught a TypeScript type-only import issue; it was corrected. The ledger rules were checked against the brief, especially half-up discount rounding, course discount totals, receipt formatting, and Dhaka-day boundaries.
- **Second tool:** Claude Code, used later to review the code against the brief, run concurrency and failure checks, fix what they found, move the use cases from Infrastructure into the Application layer, write the branch due report, the PostgreSQL tests, the mocked unit tests, the CI workflow and the load test, check the UI in headless Chrome, and help with Git history and commits.
- **Where the AI-written code was wrong:** these were found by that review, mostly by running the API against temporary PostgreSQL and Redis containers:
  - Two API instances under 400 concurrent payments failed 272 of them with `too many clients`.
  - With Redis stopped, catalog reads returned `500`, and creating a branch saved it but still reported an error.
  - A fractional amount or fee produced a server error that no UI element displayed.
  - `DECISIONS.md` said the cache was invalidated before the database write; the code did it after.
  - The admission preview could show a discount 1 taka lower than the saved value (floating-point rounding).
  - "Refresh list" with the API stopped showed nothing and only logged a console error; the headless browser check found it.
- **Found by me in the first AI-generated version:**
  - It did not follow a design pattern or reuse code; I pointed this out and had it restructured.
  - There was no server-side validation.
  - Validation messages did not appear under the input fields; I got this fixed.
- **Structure:** the first AI-generated version did not follow Clean Architecture; all use cases sat in one class in Infrastructure, and the frontend had likewise started with everything in one place. I asked for a proper but simple structure: the frontend is split into pages, components, hooks and services, and the use cases were moved into Application.
- **Verification:** `dotnet build`, `dotnet test`, and `npm run build` are run for the delivered code; Docker-backed API/UI flows are additionally checked when Docker services are available.
