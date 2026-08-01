import { useEffect, useMemo, useState } from 'react'
import { getConversionById } from '../services/api'

export type ConversionAuditView = {
  auditId: string
  amount: number
  fromCurrency: string
  toCurrency: string
  rate: number
  convertedAmount: number
  providerDate: string
  executedAtUtc: string
}

export default function ConversionAuditTrail(props: {
  audits: ConversionAuditView[]
  onAuditsChange: (next: ConversionAuditView[]) => void
  onAuditUpdated: () => Promise<void>
}) {
  const [selectedId, setSelectedId] = useState<string | null>(null)
  const selected = useMemo(() => props.audits.find((a) => a.auditId === selectedId) ?? null, [props.audits, selectedId])

  const [expanded, setExpanded] = useState<ConversionAuditView | null>(null)
  const [loading, setLoading] = useState(false)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    if (!selectedId) return
    if (selected) {
      setExpanded(selected)
      return
    }
    setExpanded(null)
  }, [selectedId, selected])

  async function loadDetails(id: string) {
    setLoading(true)
    setError(null)
    try {
      const details = await getConversionById(id)
      setExpanded({
        auditId: details.auditId,
        amount: details.amount,
        fromCurrency: details.fromCurrency,
        toCurrency: details.toCurrency,
        rate: details.rate,
        convertedAmount: details.convertedAmount,
        providerDate: details.providerDate,
        executedAtUtc: details.executedAtUtc,
      })
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Failed to load audit')
    } finally {
      setLoading(false)
    }
  }

  return (
    <div>
      <h2 className="sectionTitle">Audit Trail</h2>

      {props.audits.length === 0 ? <div className="muted">No conversions yet.</div> : null}

      <div className="list">
        {props.audits.map((a) => (
          <button
            key={a.auditId}
            className={`listItem ${selectedId === a.auditId ? 'selected' : ''}`}
            onClick={() => {
              setSelectedId(a.auditId)
              void loadDetails(a.auditId)
            }}
            type="button"
            disabled={loading}
          >
            <div className="listMain">
              <div className="listTitle">
                {a.fromCurrency} → {a.toCurrency}
              </div>
              <div className="listMeta">Rate {a.rate} · {new Date(a.executedAtUtc).toISOString()}</div>
            </div>
            <div className="listAmount">{a.convertedAmount}</div>
          </button>
        ))}
      </div>

      {loading ? <div className="muted">Loading audit…</div> : null}
      {error ? <div className="error">{error}</div> : null}

      {expanded ? (
        <div className="details">
          <div className="detailsRow">
            <span className="muted">Audit ID</span>
            <span className="mono">{expanded.auditId}</span>
          </div>
          <div className="detailsRow">
            <span className="muted">Request</span>
            <span>
              {expanded.amount} {expanded.fromCurrency} → {expanded.toCurrency}
            </span>
          </div>
          <div className="detailsRow">
            <span className="muted">Converted</span>
            <span>
              {expanded.convertedAmount} {expanded.toCurrency}
            </span>
          </div>
          <div className="detailsRow">
            <span className="muted">Rate</span>
            <span>{expanded.rate}</span>
          </div>
          <div className="detailsRow">
            <span className="muted">Provider Date</span>
            <span>{expanded.providerDate}</span>
          </div>
          <div className="detailsRow">
            <span className="muted">Executed At (UTC)</span>
            <span>{expanded.executedAtUtc}</span>
          </div>
          <button className="secondary" type="button" onClick={async () => props.onAuditUpdated()}>
            Refresh recent
          </button>
        </div>
      ) : null}
    </div>
  )
}
