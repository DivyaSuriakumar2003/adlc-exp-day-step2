import { useEffect, useState } from 'react'
import CurrencyConversionForm from './components/CurrencyConversionForm'
import ConversionAuditTrail, { type ConversionAuditView } from './components/ConversionAuditTrail'
import { listRecentConversions } from './services/api'

export default function App() {
  const [audits, setAudits] = useState<ConversionAuditView[]>([])

  async function refresh() {
    const next = await listRecentConversions({ limit: 10 })
    setAudits(next)
  }

  useEffect(() => {
    refresh().catch(() => {
      // Keep UI usable even if backend is temporarily unavailable.
    })
  }, [])

  return (
    <div className="page">
      <header className="header">
        <div>
          <h1>Real-Time Currency Conversion</h1>
          <p className="muted">Conversion results are written to an immutable audit trail.</p>
        </div>
      </header>

      <main className="grid">
        <section className="card">
          <CurrencyConversionForm
            onCreated={async () => {
              await refresh()
            }}
            onError={() => {
              // error state is handled inside the form
            }}
          />
        </section>

        <section className="card">
          <ConversionAuditTrail audits={audits} onAuditsChange={setAudits} onAuditUpdated={refresh} />
        </section>
      </main>
    </div>
  )
}
