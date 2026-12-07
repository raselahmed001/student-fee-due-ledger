# Student Fee Ledger — web UI

React and TypeScript (Vite). The root [README](../README.md) describes running the whole system.

```powershell
Copy-Item .env.example .env.local   # set VITE_API_BASE_URL if the API is not on http://localhost:8080
npm ci
npm run dev                          # http://localhost:5173
```

`npm run build` type-checks and builds; `npm run lint` runs Oxlint.
