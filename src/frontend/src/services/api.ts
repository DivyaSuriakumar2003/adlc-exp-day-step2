import type { ConversionAuditView } from '../components/ConversionAuditTrail'

type CreateConversionRequest = {
  amount: number
  fromCurrency: string
  toCurrency: string
}

type CreateConversionResponse = {
  auditId: string
  convertedAmount: number
  rate: number
  providerDate: string
  executedAtUtc: string
}

type GetConversionResponse = {
  auditId: string
  amount: number
  fromCurrency: string
  toCurrency: string
  rate: number
  convertedAmount: number
  providerDate: string
  executedAtUtc: string
  providerRawJson: string
}

export function resolveApiBaseUrl(): string {
  const v = (window as any).__VITE_API_URL__
  return typeof v === 'string' ? v : ''
}

function apiBase() {
  return resolveApiBaseUrl()
}

function url(path: string) {
  const base = apiBase()
  return base ? `${base}${path}` : path
}

export async function createConversion(input: CreateConversionRequest): Promise<CreateConversionResponse> {
  const res = await fetch(url('/api/conversions'), {
    method: 'POST',
    headers: { 'content-type': 'application/json' },
    body: JSON.stringify({
      amount: input.amount,
      fromCurrency: input.fromCurrency,
      toCurrency: input.toCurrency,
    }),
  })

  if (!res.ok) {
    const details = await safeParseProblemDetails(res)
    throw new Error(details ?? `Request failed with status ${res.status}`)
  }

  return (await res.json()) as CreateConversionResponse
}

export async function getConversionById(auditId: string): Promise<GetConversionResponse> {
  const res = await fetch(url(`/api/conversions/${encodeURIComponent(auditId)}`))
  if (!res.ok) {
    const details = await safeParseProblemDetails(res)
    throw new Error(details ?? `Request failed with status ${res.status}`)
  }
  return (await res.json()) as GetConversionResponse
}

export async function listRecentConversions(opts: { limit: number }): Promise<ConversionAuditView[]> {
  const res = await fetch(url(`/api/conversions?limit=${encodeURIComponent(String(opts.limit))}`))
  if (!res.ok) {
    const details = await safeParseProblemDetails(res)
    throw new Error(details ?? `Request failed with status ${res.status}`)
  }

  const data = (await res.json()) as GetConversionResponse[]
  return data.map(toAuditView)
}

function toAuditView(x: GetConversionResponse): ConversionAuditView {
  return {
    auditId: x.auditId,
    amount: x.amount,
    fromCurrency: x.fromCurrency,
    toCurrency: x.toCurrency,
    rate: x.rate,
    convertedAmount: x.convertedAmount,
    providerDate: x.providerDate,
    executedAtUtc: x.executedAtUtc,
  }
}

async function safeParseProblemDetails(res: Response): Promise<string | null> {
  try {
    const body = (await res.json()) as any
    if (body?.title && body?.detail) return `${body.title}: ${body.detail}`
    if (body?.detail) return String(body.detail)
    return null
  } catch {
    return null
  }
}
