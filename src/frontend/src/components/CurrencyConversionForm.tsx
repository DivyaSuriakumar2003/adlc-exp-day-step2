import { useState } from 'react'
import { createConversion } from '../services/api'

export default function CurrencyConversionForm(props: {
  onCreated: () => Promise<void>
  onError: () => void
}) {
  const [amount, setAmount] = useState('')
  const [fromCurrency, setFromCurrency] = useState('USD')
  const [toCurrency, setToCurrency] = useState('EUR')
  const [submitting, setSubmitting] = useState(false)
  const [error, setError] = useState<string | null>(null)

  const [latest, setLatest] = useState<{
    auditId: string
    convertedAmount: number
    rate: number
    providerDate: string
    executedAtUtc: string
  } | null>(null)

  async function onSubmit(e: React.FormEvent) {
    e.preventDefault()
    setError(null)

    const n = Number(amount)
    if (!Number.isFinite(n) || n <= 0) {
      setError('Amount must be a positive number.')
      return
    }

    setSubmitting(true)
    try {
      const res = await createConversion({ amount: n, fromCurrency, toCurrency })
      setLatest(res)
      await props.onCreated()
    } catch (err) {
      props.onError()
      setError(err instanceof Error ? err.message : 'Conversion failed')
    } finally {
      setSubmitting(false)
    }
  }

  return (
    <div>
      <h2 className="sectionTitle">Convert</h2>
      <form className="form" onSubmit={onSubmit}>
        <label className="field">
          <span>Amount</span>
          <input inputMode="decimal" value={amount} onChange={(e) => setAmount(e.target.value)} placeholder="100.00" />
        </label>

        <div className="row2">
          <label className="field">
            <span>From</span>
            <input value={fromCurrency} onChange={(e) => setFromCurrency(e.target.value)} placeholder="USD" />
          </label>
          <label className="field">
            <span>To</span>
            <input value={toCurrency} onChange={(e) => setToCurrency(e.target.value)} placeholder="EUR" />
          </label>
        </div>

        <button className="primary" type="submit" disabled={submitting}>
          {submitting ? 'Converting…' : 'Convert & Audit'}
        </button>
      </form>

      {error ? <div className="error">{error}</div> : null}

      {latest ? (
        <div className="result">
          <div className="resultRow">
            <span className="muted">Converted Amount</span>
            <strong>{latest.convertedAmount}</strong>
          </div>
          <div className="resultRow">
            <span className="muted">Rate</span>
            <strong>{latest.rate}</strong>
          </div>
          <div className="resultRow">
            <span className="muted">Provider Date</span>
            <strong>{latest.providerDate}</strong>
          </div>
          <div className="resultRow">
            <span className="muted">Executed At (UTC)</span>
            <strong>{latest.executedAtUtc}</strong>
          </div>
          <div className="resultRow">
            <span className="muted">Audit ID</span>
            <strong>{latest.auditId}</strong>
          </div>
        </div>
      ) : null}
    </div>
  )
}
