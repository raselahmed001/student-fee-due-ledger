import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import './presentation/index.css'
import { LedgerService } from './services/LedgerService'
import { HttpLedgerGateway } from './infrastructure/http/HttpLedgerGateway'
import App from './presentation/App.tsx'

const ledger = new LedgerService(new HttpLedgerGateway())

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <App ledger={ledger} />
  </StrictMode>,
)
