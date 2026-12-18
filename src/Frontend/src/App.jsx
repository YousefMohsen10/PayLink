/* eslint-disable react/prop-types */
import { useEffect, useMemo, useState } from 'react'

const sections = [
  {
    id: 'overview',
    label: 'Overview',
    description: 'Check the API and inspect the main PayLink service areas.',
    actions: [
      { id: 'health', title: 'API health', method: 'GET', path: '/api/health', description: 'Check whether the API host is responding.' },
      { id: 'root', title: 'API root', method: 'GET', path: 'http://localhost:5080/', description: 'Call the backend root directly. Change localhost:5080 if your API uses another host or port.' },
      { id: 'openapi', title: 'OpenAPI document', method: 'GET', path: 'http://localhost:5080/openapi/v1.json', description: 'Open the generated API document directly from the backend.' },
      { id: 'billers', title: 'Active billers', method: 'GET', path: '/api/billers/', description: 'Load the active biller catalog.' },
      { id: 'wallet', title: 'My wallet', method: 'GET', path: '/api/wallets/me', description: 'Load the signed-in customer wallet summary.' },
    ],
  },
  {
    id: 'auth',
    label: 'Authentication',
    description: 'Register or sign in. A successful login automatically applies the returned JWT to protected requests.',
    actions: [
      { id: 'register', title: 'Register account', method: 'POST', path: '/api/auth/register', body: '{\n  "fullName": "Demo Customer",\n  "email": "customer@example.com",\n  "phoneNumber": "01000000000",\n  "password": "ChangeThis123!",\n  "role": "Customer"\n}', description: 'Create a customer account using the RegisterAccountCommand contract.' },
      { id: 'login', title: 'Login', method: 'POST', path: '/api/auth/login', body: '{\n  "email": "customer@example.com",\n  "password": "ChangeThis123!"\n}', description: 'Sign in. The returned access token is applied automatically to protected requests.' },
      { id: 'verify-account', title: 'Verify account', method: 'PATCH', path: '/api/admin/accounts/REPLACE_WITH_ACCOUNT_ID/verify', description: 'Verify an account (Admin role required).' },
    ],
  },
  {
    id: 'wallet',
    label: 'Wallet',
    description: 'Inspect wallet balances and ledger entries, or submit an idempotent top-up.',
    actions: [
      { id: 'wallet-summary', title: 'Wallet summary', method: 'GET', path: '/api/wallets/me', description: 'Read the current wallet summary.' },
      { id: 'wallet-ledger', title: 'Ledger history', method: 'GET', path: '/api/wallets/me/transactions?page=1&pageSize=20', description: 'Read a page of immutable wallet ledger entries.' },
      { id: 'card-topup', title: 'Card top-up', method: 'POST', path: '/api/wallets/top-up/card', body: '{\n  "amount": 100,\n  "idempotencyKey": ""\n}', idempotency: true, description: 'Submit a card top-up with an Idempotency-Key header.' },
      { id: 'agent-topup', title: 'Agent cash top-up', method: 'POST', path: '/api/agent/wallets/REPLACE_WITH_WALLET_ID/top-up', body: "{\n  \"amount\": 100,\n  \"idempotencyKey\": \"\",\n  \"receiptReference\": \"CASH-RECEIPT-001\"\n}", idempotency: true, description: 'Credit a customer wallet with an agent cash receipt (Agent role required).' },
    ],
  },
  {
    id: 'bills',
    label: 'Billers',
    description: 'Browse available providers and services before starting a bill inquiry.',
    actions: [
      { id: 'active-billers', title: 'Active billers', method: 'GET', path: '/api/billers/', description: 'List active billers.' },
      { id: 'biller-services', title: 'Biller services', method: 'GET', path: '/api/billers/ElectroCo/services', description: 'Replace ElectroCo with the selected biller code.' },
      { id: 'service-details', title: 'Service details', method: 'GET', path: '/api/billers/ElectroCo/services/ELECTRICITY', description: 'Replace the biller and service codes.' },
      { id: 'bill-inquiry', title: 'Bill inquiry', method: 'POST', path: '/api/payments/inquiry', body: '{\n  "billerCode": "ElectroCo",\n  "serviceCode": "ELECTRICITY",\n  "inputs": {\n    "accountNumber": "123456789"\n  }\n}', description: 'Check bill details using the BillInquiryCommand contract.' },
    ],
  },
  {
    id: 'payments',
    label: 'Payments',
    description: 'Pay an inquired bill, check its status, and request a post-completion refund.',
    actions: [
      { id: 'pay-bill', title: 'Pay bill', method: 'POST', path: '/api/payments/', body: '{\n  "billerCode": "ElectroCo",\n  "serviceCode": "ELECTRICITY",\n  "billAmount": 100,\n  "inputs": {\n    "accountNumber": "123456789"\n  }\n}', idempotency: true, description: 'Pay the bill using a unique Idempotency-Key header.' },
      { id: 'payment-status', title: 'Payment status', method: 'GET', path: '/api/payments/REPLACE_WITH_PAYMENT_REFERENCE', description: 'Replace the final path segment with the payment reference.' },
      { id: 'refund-request', title: 'Create refund request', method: 'POST', path: '/api/payments/REPLACE_WITH_PAYMENT_REFERENCE/refund-requests', body: '{\n  "reason": "Customer requested a review"\n}', description: 'Create a support-reviewed refund request for a completed payment.' },
    ],
  },
  {
    id: 'support',
    label: 'Support',
    description: 'Review payment timelines, refund requests, and account block status.',
    actions: [
      { id: 'support-timeline', title: 'Payment timeline', method: 'GET', path: '/api/support/payments/REPLACE_WITH_PAYMENT_REFERENCE', description: 'Load the support timeline for a payment reference (Support or Admin role required).' },
      { id: 'refund-review', title: 'Review refund request', method: 'PATCH', path: '/api/support/refund-requests/REPLACE_WITH_REFUND_ID', body: '{\n  "approve": true,\n  "reviewNote": "Reviewed by support"\n}', description: 'Approve or reject a refund request.' },
      { id: 'account-block', title: 'Block or unblock account', method: 'PATCH', path: '/api/support/accounts/REPLACE_WITH_ACCOUNT_ID/block', body: '{\n  "isBlocked": true,\n  "reason": "Manual support review"\n}', description: 'Update the manual account block status.' },
    ],
  },
  {
    id: 'reconciliation',
    label: 'Reconciliation',
    description: 'Inspect reconciliation reports and daily totals. Settlement upload accepts multipart form data.',
    actions: [
      { id: 'reconciliation-reports', title: 'Reconciliation reports', method: 'GET', path: '/api/reconciliation/reports/2026-12-18', description: 'Replace the date with the business date (YYYY-MM-DD).' },
      { id: 'daily-totals', title: 'Daily totals', method: 'GET', path: '/api/reports/daily-totals/2026-12-18', description: 'Optional billerCode query parameter can narrow the report.' },
      { id: 'audit-logs', title: 'Audit logs', method: 'GET', path: '/api/audit-logs?page=1&pageSize=50', description: 'Read audit records (Admin or Support role required).' },
    ],
  },
  {
    id: 'admin',
    label: 'Administration',
    description: 'Inspect biller, fee, and fraud administration settings.',
    actions: [
      { id: 'admin-billers', title: 'Biller administration', method: 'GET', path: '/api/admin/billers/', description: 'List configured billers (Admin role required).' },
      { id: 'create-biller', title: 'Create biller', method: 'POST', path: '/api/admin/billers/', body: "{\n  \"billerCode\": \"NEWBILLER\",\n  \"name\": \"New Biller\",\n  \"category\": \"Electricity\",\n  \"protocol\": \"RestJson\",\n  \"integrationType\": \"Rest\",\n  \"adapterKey\": \"newbiller\"\n}", description: 'Create a biller using CreateBillerCommand.' },
      { id: 'update-biller', title: 'Update biller', method: 'PUT', path: '/api/admin/billers/REPLACE_WITH_BILLER_ID', body: "{\n  \"name\": \"Updated Biller\",\n  \"category\": \"Electricity\",\n  \"protocol\": \"RestJson\",\n  \"integrationType\": \"Rest\",\n  \"adapterKey\": \"newbiller\"\n}", description: 'Update biller configuration using UpdateBillerCommand.' },
      { id: 'enable-biller', title: 'Enable biller', method: 'PATCH', path: '/api/admin/billers/REPLACE_WITH_BILLER_ID/enable', description: 'Enable a configured biller.' },
      { id: 'disable-biller', title: 'Disable biller', method: 'PATCH', path: '/api/admin/billers/REPLACE_WITH_BILLER_ID/disable', description: 'Disable a configured biller.' },
      { id: 'delete-biller', title: 'Delete biller', method: 'DELETE', path: '/api/admin/billers/REPLACE_WITH_BILLER_ID', description: 'Delete a biller (Admin role required).' },
      { id: 'create-biller-service', title: 'Create biller service', method: 'POST', path: '/api/admin/billers/REPLACE_WITH_BILLER_ID/services', body: "{\n  \"serviceCode\": \"ELECTRICITY\",\n  \"name\": \"Electricity\",\n  \"description\": \"Electricity bill payment\",\n  \"minimumAmount\": 1,\n  \"maximumAmount\": 100000,\n  \"supportsInquiry\": true,\n  \"requiredFields\": [\n    {\n      \"fieldName\": \"accountNumber\",\n      \"displayName\": \"Account Number\",\n      \"dataType\": \"String\",\n      \"isRequired\": true,\n      \"validationRegex\": \"^[0-9]{6,20}$\",\n      \"displayOrder\": 1\n    }\n  ]\n}", description: 'Create a biller service and its required input fields.' },
      { id: 'update-biller-service', title: 'Update biller service', method: 'PUT', path: '/api/admin/billers/services/REPLACE_WITH_SERVICE_ID', body: "{\n  \"name\": \"Electricity\",\n  \"description\": \"Electricity bill payment\",\n  \"minimumAmount\": 1,\n  \"maximumAmount\": 100000,\n  \"supportsInquiry\": true\n}", description: 'Update service details using UpdateBillerServiceCommand.' },
      { id: 'enable-biller-service', title: 'Enable biller service', method: 'PATCH', path: '/api/admin/billers/services/REPLACE_WITH_SERVICE_ID/enable', description: 'Enable a configured biller service.' },
      { id: 'disable-biller-service', title: 'Disable biller service', method: 'PATCH', path: '/api/admin/billers/services/REPLACE_WITH_SERVICE_ID/disable', description: 'Disable a configured biller service.' },
      { id: 'delete-biller-service', title: 'Delete biller service', method: 'DELETE', path: '/api/admin/billers/services/REPLACE_WITH_SERVICE_ID', description: 'Delete a biller service (Admin role required).' },
      { id: 'fee-config', title: 'Fee configuration', method: 'GET', path: '/api/admin/config/fees/', description: 'Read current fee settings.' },
      { id: 'update-fees', title: 'Update fee configuration', method: 'PUT', path: '/api/admin/config/fees/', body: "{\n  \"rules\": [\n    {\n      \"billerCode\": \"ELECTROCO\",\n      \"name\": \"Electricity fixed fee\",\n      \"feeType\": \"Fixed\",\n      \"fixedAmount\": 2.5\n    }\n  ],\n  \"promotion\": null,\n  \"agentCommissionRate\": 0.05,\n  \"reason\": \"Update demo fee configuration\"\n}", description: 'Update fees using UpdateFeeConfigRequest (Admin role required).' },
      { id: 'fraud-config', title: 'Fraud limits', method: 'GET', path: '/api/admin/config/fraud-limits/', description: 'Read current fraud limits.' },
      { id: 'update-fraud', title: 'Update fraud limits', method: 'PUT', path: '/api/admin/config/fraud-limits/', body: "{\n  \"basicDailyLimit\": 5000,\n  \"verifiedDailyLimit\": 50000,\n  \"minSinglePayment\": 1,\n  \"maxSinglePayment\": 10000,\n  \"velocityMaxAttempts\": 5,\n  \"velocityWindowSeconds\": 60,\n  \"velocityBlockMinutes\": 15,\n  \"reason\": \"Update demo fraud limits\"\n}", description: 'Update fraud limits using UpdateFraudLimitsRequest (Admin role required).' },
    ],
  },
]

function ActionCard({ action, onRun, busy }) {
  const [path, setPath] = useState(action.path)
  const [body, setBody] = useState(action.body ?? '')
  const [idempotencyKey, setIdempotencyKey] = useState('')

  return (
    <form
      className="action-card"
      onSubmit={(event) => {
        event.preventDefault()
        onRun(action, { path, body, idempotencyKey })
      }}
    >
      <div className="action-heading">
        <div>
          <h3>{action.title}</h3>
          <p>{action.description}</p>
        </div>
        <span className={`method method-${action.method.toLowerCase()}`}>{action.method}</span>
      </div>
      <label>
        Request path
        <input value={path} onChange={(event) => setPath(event.target.value)} spellCheck="false" />
      </label>
      {action.body !== undefined && (
        <label>
          JSON body
          <textarea value={body} onChange={(event) => setBody(event.target.value)} rows={5} spellCheck="false" />
        </label>
      )}
      {action.idempotency && (
        <label>
          Idempotency-Key
          <input value={idempotencyKey} onChange={(event) => setIdempotencyKey(event.target.value)} placeholder="Unique key for this operation" />
        </label>
      )}
      <button type="submit" disabled={busy || !path.startsWith('/')}>
        {busy ? 'Sending…' : 'Send request'}
      </button>
    </form>
  )
}

function SettlementUpload({ onUpload, busy }) {
  const [billerCode, setBillerCode] = useState('ElectroCo')
  const [businessDate, setBusinessDate] = useState('2026-12-18')
  const [file, setFile] = useState(null)
  const [complete, setComplete] = useState(false)

  return (
    <form className="action-card upload-card" onSubmit={(event) => { event.preventDefault(); onUpload({ billerCode, businessDate, file, complete }) }}>
      <div className="action-heading">
        <div><h3>Upload settlement file</h3><p>Submit a CSV or settlement file to the reconciliation endpoint.</p></div>
        <span className="method method-post">POST</span>
      </div>
      <label>Biller code<input value={billerCode} onChange={(event) => setBillerCode(event.target.value)} /></label>
      <label>Business date<input type="date" value={businessDate} onChange={(event) => setBusinessDate(event.target.value)} /></label>
      <label>Settlement file<input type="file" onChange={(event) => setFile(event.target.files?.[0] ?? null)} required /></label>
      <label className="checkbox-label"><input type="checkbox" checked={complete} onChange={(event) => setComplete(event.target.checked)} /> Complete settlement file</label>
      <button type="submit" disabled={busy || !file}>{busy ? 'Uploading…' : 'Upload settlement'}</button>
    </form>
  )
}

export default function App() {
  const [activeSection, setActiveSection] = useState('overview')
  const [apiBase, setApiBase] = useState('')
  const [token, setToken] = useState('')
  const [busyId, setBusyId] = useState('')
  const [response, setResponse] = useState(null)
  const [requestError, setRequestError] = useState('')
  const [health, setHealth] = useState({ state: 'checking', message: 'Checking API connection…' })

  const selected = useMemo(() => sections.find((section) => section.id === activeSection) ?? sections[0], [activeSection])

  async function sendRequest(action, values) {
    setBusyId(action.id)
    setRequestError('')
    const headers = {}
    if (token.trim()) headers.Authorization = `Bearer ${token.trim()}`
    if (action.method !== 'GET' && action.method !== 'DELETE') headers['Content-Type'] = 'application/json'
    const generatedIdempotencyKey = action.idempotency
      ? (values.idempotencyKey.trim() || crypto.randomUUID())
      : ''
    if (generatedIdempotencyKey) headers['Idempotency-Key'] = generatedIdempotencyKey

    let requestBody
    if (action.method !== 'GET' && action.method !== 'DELETE' && values.body.trim()) {
      try {
        const parsedBody = JSON.parse(values.body)
if (action.id === 'card-topup' || action.id === 'agent-topup') parsedBody.idempotencyKey = generatedIdempotencyKey
        requestBody = JSON.stringify(parsedBody)
      } catch {
        setRequestError('The request body is not valid JSON.')
        setBusyId('')
        return
      }
    }

    try {
      const base = apiBase.trim().replace(/\/$/, '')
const requestUrl = /^https?:\\/\\//i.test(values.path) ? values.path : `${base}${values.path}`
      const result = await fetch(requestUrl
      const raw = await result.text()
      let data = raw
      try { data = raw ? JSON.parse(raw) : null } catch { /* Keep plain-text responses readable. */ }
      if (result.ok && action.id === 'login' && typeof data?.accessToken === 'string') {
        setToken(data.accessToken)
      }
      setResponse({ title: action.title, method: action.method, path: values.path, status: result.status, ok: result.ok, data })
    } catch (error) {
      setRequestError(error instanceof Error ? error.message : 'The request failed.')
      setResponse(null)
    } finally {
      setBusyId('')
    }
  }

  async function uploadSettlement(values) {
    if (!values.file) return
    setBusyId('settlement-upload')
    setRequestError('')
    try {
      const form = new FormData()
      form.append('file', values.file)
      form.append('isCompleteSettlementFile', String(values.complete))
      const base = apiBase.trim().replace(/\/$/, '')
      const path = `/api/reconciliation/${encodeURIComponent(values.billerCode)}/${values.businessDate}`
      const headers = token.trim() ? { Authorization: `Bearer ${token.trim()}` } : {}
      const result = await fetch(`${base}${path}`, { method: 'POST', headers, body: form })
      const raw = await result.text()
      let data = raw
      try { data = raw ? JSON.parse(raw) : null } catch { /* Keep plain-text responses readable. */ }
      setResponse({ title: 'Settlement upload', method: 'POST', path, status: result.status, ok: result.ok, data })
    } catch (error) {
      setRequestError(error instanceof Error ? error.message : 'The upload failed.')
      setResponse(null)
    } finally {
      setBusyId('')
    }
  }

  useEffect(() => {
    const base = apiBase.trim().replace(/\/$/, '')
    fetch(`${base}/api/health`)
      .then(async (result) => {
        if (!result.ok) throw new Error(`API returned ${result.status}`)
        const data = await result.json()
        setHealth({ state: 'healthy', message: `${data.service ?? 'PayLink API'} is ${String(data.status ?? 'running').toLowerCase()}` })
      })
      .catch(() => setHealth({ state: 'unavailable', message: 'API is unavailable. Start the backend or check the API URL.' }))
  }, [apiBase])

  return (
    <main className="app-shell">
      <aside className="sidebar">
        <a className="brand" href="#top" aria-label="PayLink home"><span className="brand-icon">P</span><span>PayLink<small>OPERATIONS CONSOLE</small></span></a>
        <div className="nav-label">WORKSPACE</div>
        <nav aria-label="Main navigation">
          {sections.map((section) => (
            <button key={section.id} className={activeSection === section.id ? 'nav-item active' : 'nav-item'} onClick={() => setActiveSection(section.id)}>
              <span>{section.label}</span><span className="nav-chevron">›</span>
            </button>
          ))}
        </nav>
        <div className="sidebar-footer"><span className="sidebar-pulse" /> Phase 2 demo workspace</div>
      </aside>

      <section className="main-area" id="top">
        <header className="topbar">
          <div><span className="breadcrumb">PAYLINK / WORKSPACE</span><h1>{selected.label}</h1></div>
          <div className={`health-pill ${health.state}`}><span />{health.message}</div>
        </header>

        <div className="content">
          <section className="connection-panel">
            <div className="connection-title"><span className="connection-icon">↗</span><div><strong>API connection</strong><small>Configure the API host and your JWT for protected operations.</small></div></div>
            <label>API base URL<input value={apiBase} onChange={(event) => setApiBase(event.target.value)} placeholder="Leave empty to use the current host" /></label>
            <label className="token-field">Bearer token<input type="password" value={token} onChange={(event) => setToken(event.target.value)} placeholder="Paste the access token returned by login" /></label>
          </section>

          <div className="section-intro"><div><span className="eyebrow">PAYLINK SERVICES</span><h2>{selected.label}</h2></div><p>{selected.description}</p></div>

          {activeSection === 'reconciliation' && <SettlementUpload onUpload={uploadSettlement} busy={busyId === 'settlement-upload'} />}

          <div className="action-grid">
            {selected.actions.map((action) => <ActionCard key={action.id} action={action} onRun={sendRequest} busy={busyId === action.id} />)}
          </div>

          {requestError && <div className="error-banner" role="alert">{requestError}</div>}
          {response && (
            <section className="response-panel">
              <div className="response-heading"><div><span className="eyebrow">LATEST RESULT</span><h2>{response.title}</h2><small>{response.method} {response.path}</small></div><span className={response.ok ? 'response-status success' : 'response-status failure'}>{response.status}</span></div>
              <pre>{typeof response.data === 'string' ? response.data : JSON.stringify(response.data, null, 2)}</pre>
            </section>
          )}
          <footer className="page-footer">PayLink · Phase 2 · API-driven demonstration interface</footer>
        </div>
      </section>
    </main>
  )
}
