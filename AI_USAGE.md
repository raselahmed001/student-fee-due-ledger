# AI usage

- **Tool:** Copilot SDK in VS Code, used to scaffold and implement the .NET API, React screens, documentation, and focused tests.
- **Review:** Build and test runs caught a TypeScript type-only import issue; it was corrected. The ledger rules were checked against the brief, especially half-up discount rounding, course discount totals, receipt formatting, and Dhaka-day boundaries.
- **Verification:** `dotnet build`, `dotnet test`, and `npm run build` are run for the delivered code; Docker-backed API/UI flows are additionally checked when Docker services are available.
