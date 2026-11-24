import { useEffect, useState } from 'react'

export default function App() {
  const [health, setHealth] = useState({ state: 'checking', message: 'Checking API connection?' })

  useEffect(() => {
    let active = true
    fetch('/api/health')
      .then((response) => {
        if (!response.ok) throw new Error(`API returned ${response.status}`)
        return response.json()
      })
      .then((data) => { if (active) setHealth({ state: 'healthy', message: `${data.service} is ${data.status.toLowerCase()}` }) })
      .catch(() => { if (active) setHealth({ state: 'unavailable', message: 'The API is currently unavailable.' }) })
    return () => { active = false }
  }, [])

  return (
    <main className="page-shell">
      <section className="welcome-card" aria-labelledby="welcome-title">
        <div className="brand-mark" aria-hidden="true">P</div>
        <p className="eyebrow">PROJECT FOUNDATION</p>
        <h1 id="welcome-title">Welcome to PayLink</h1>
        <p className="intro">Your project workspace is ready. This page confirms the frontend and API can communicate.</p>
        <div className={`api-status ${health.state}`} role="status">
          <span className="status-dot" />
          <span>{health.message}</span>
        </div>
        <footer>Phase 1 ? React + ASP.NET Core</footer>
      </section>
    </main>
  )
}
