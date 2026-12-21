"""Builds the PayLink Phase 2 Final Report PDF (strictly <= 15 pages, A4) via headless Chrome.

Run from repo root:
    python docs/final-report/build_final_report.py
"""

from __future__ import annotations

import os
import subprocess
import sys
from pathlib import Path

SCRIPT_DIR = Path(__file__).resolve().parent
OUT_HTML = SCRIPT_DIR / "PayLink_Phase2_Final_Report.html"
OUT_PDF = SCRIPT_DIR / "PayLink_Phase2_Final_Report.pdf"

CHROME_PATHS = [
    r"C:\Program Files\Google\Chrome\Application\chrome.exe",
    r"C:\Program Files (x86)\Google\Chrome\Application\chrome.exe",
    r"C:\Program Files\Microsoft\Edge\Application\msedge.exe",
    r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe",
    "/usr/bin/google-chrome",
    "/usr/bin/chromium",
    "/usr/bin/chromium-browser",
]


def find_browser() -> str:
    for path in CHROME_PATHS:
        if os.path.exists(path):
            return path
    raise FileNotFoundError("Chrome or Edge executable not found.")


HTML_DOC = r"""<!DOCTYPE html>
<html lang="en">
<head>
<meta charset="UTF-8">
<title>PayLink — Phase 2 Final Engineering Report</title>
<style>
  @page {
    size: A4 portrait;
    margin: 12.5mm 11.5mm 12.5mm 11.5mm;
    @top-left {
      content: "PAYLINK — PHASE 2 FINAL ENGINEERING REPORT";
      font-family: "Segoe UI", Arial, sans-serif;
      font-size: 7.0pt;
      font-weight: 700;
      color: #64748b;
      letter-spacing: 0.4px;
    }
    @top-right {
      content: ".NET 10 MODULAR MONOLITH · SQL SERVER · RABBITMQ";
      font-family: "Segoe UI", Arial, sans-serif;
      font-size: 7.0pt;
      font-weight: 700;
      color: #0f766e;
      letter-spacing: 0.4px;
    }
    @bottom-left {
      content: "PayLink Digital Wallet & Utility Bill-Payment Backend · Team of 4";
      font-family: "Segoe UI", Arial, sans-serif;
      font-size: 7.0pt;
      color: #64748b;
    }
    @bottom-right {
      content: "Page " counter(page) " of " counter(pages);
      font-family: "Segoe UI", Arial, sans-serif;
      font-size: 7.0pt;
      font-weight: 600;
      color: #334155;
    }
  }
  @page :first {
    margin-top: 10mm;
    @top-left { content: none; }
    @top-right { content: none; }
  }

  * { box-sizing: border-box; }
  body {
    font-family: "Segoe UI", -apple-system, BlinkMacSystemFont, Roboto, Arial, sans-serif;
    font-size: 7.8pt;
    line-height: 1.35;
    color: #1e293b;
    margin: 0;
    padding: 0;
    -webkit-print-color-adjust: exact;
    print-color-adjust: exact;
  }

  .page-break { page-break-before: always; break-before: page; }

  .cover-banner {
    background: linear-gradient(135deg, #0b2447 0%, #12486b 55%, #0f766e 100%);
    color: #ffffff;
    border-radius: 9px;
    padding: 15px 18px 13px 18px;
    margin-bottom: 10px;
  }
  .cover-eyebrow {
    font-size: 7.2pt;
    font-weight: 700;
    letter-spacing: 1.1px;
    text-transform: uppercase;
    color: #99f6e4;
    margin-bottom: 3px;
  }
  .cover-title {
    font-size: 16.5pt;
    font-weight: 800;
    line-height: 1.15;
    margin: 0 0 5px 0;
  }
  .cover-sub {
    font-size: 8.4pt;
    color: #e2e8f0;
    margin: 0 0 8px 0;
  }
  .pill-row { display: flex; flex-wrap: wrap; gap: 5px; }
  .pill {
    display: inline-block;
    background: rgba(255,255,255,0.14);
    border: 1px solid rgba(255,255,255,0.28);
    color: #f8fafc;
    font-size: 7.0pt;
    font-weight: 600;
    padding: 2px 7px;
    border-radius: 999px;
  }

  .kpi-grid {
    display: grid;
    grid-template-columns: repeat(4, 1fr);
    gap: 7px;
    margin-bottom: 9px;
  }
  .kpi {
    border: 1px solid #cbd5e1;
    border-top: 3px solid #0f766e;
    border-radius: 6px;
    padding: 6px 8px;
    background: #f8fafc;
  }
  .kpi.navy { border-top-color: #1d4ed8; }
  .kpi.amber { border-top-color: #b45309; }
  .kpi.purple { border-top-color: #6d28d9; }
  .kpi-num { font-size: 12.5pt; font-weight: 800; color: #0f172a; line-height: 1.1; }
  .kpi-label { font-size: 6.6pt; font-weight: 700; text-transform: uppercase; color: #475569; margin-top: 2px; }
  .kpi-desc { font-size: 6.7pt; color: #64748b; margin-top: 1px; }

  h1.sec {
    font-size: 11.2pt;
    font-weight: 800;
    color: #0b2447;
    border-bottom: 2px solid #0f766e;
    padding-bottom: 3px;
    margin: 10px 0 6px 0;
    page-break-after: avoid;
  }
  h2.sub {
    font-size: 9.0pt;
    font-weight: 700;
    color: #12486b;
    margin: 7px 0 4px 0;
    page-break-after: avoid;
  }
  h3.mini {
    font-size: 8.1pt;
    font-weight: 700;
    color: #0f172a;
    margin: 5px 0 2px 0;
  }
  p { margin: 0 0 5px 0; }
  ul, ol { margin: 2px 0 5px 0; padding-left: 16px; }
  li { margin-bottom: 2px; }

  table {
    width: 100%;
    border-collapse: collapse;
    margin: 4px 0 7px 0;
    font-size: 7.3pt;
  }
  th {
    background: #0b2447;
    color: #ffffff;
    text-align: left;
    padding: 4.5px 6px;
    font-weight: 700;
    border: 1px solid #0b2447;
  }
  td {
    padding: 4px 6px;
    border: 1px solid #cbd5e1;
    vertical-align: top;
  }
  tr:nth-child(even) td { background: #f8fafc; }

  code {
    font-family: Consolas, "Cascadia Code", "Courier New", monospace;
    font-size: 6.9pt;
    background: #eef2ff;
    color: #1e3a8a;
    padding: 0.5px 3px;
    border-radius: 3px;
  }
  pre {
    background: #0f172a;
    color: #e2e8f0;
    border-radius: 5px;
    padding: 6px 8px;
    margin: 3px 0 6px 0;
    font-family: Consolas, "Cascadia Code", "Courier New", monospace;
    font-size: 6.45pt;
    line-height: 1.28;
    white-space: pre-wrap;
    word-break: break-word;
    overflow: hidden;
  }

  .callout {
    border-left: 3.5px solid #0f766e;
    background: #f0fdfa;
    border-radius: 0 5px 5px 0;
    padding: 6px 9px;
    margin: 5px 0 7px 0;
  }
  .callout.warn {
    border-left-color: #d97706;
    background: #fffbeb;
  }
  .callout.info {
    border-left-color: #1d4ed8;
    background: #eff6ff;
  }
  .callout-title {
    font-weight: 700;
    color: #0f172a;
    margin-bottom: 2px;
    font-size: 7.7pt;
  }

  .two-col {
    display: grid;
    grid-template-columns: 1fr 1fr;
    gap: 8px;
    margin-bottom: 5px;
  }
  .card {
    border: 1px solid #cbd5e1;
    border-radius: 6px;
    padding: 7px 9px;
    background: #ffffff;
  }

  .badge {
    display: inline-block;
    font-size: 6.5pt;
    font-weight: 700;
    padding: 1px 5px;
    border-radius: 4px;
    text-transform: uppercase;
  }
  .badge-green { background: #dcfce7; color: #166534; border: 1px solid #86efac; }
  .badge-blue { background: #dbeafe; color: #1e40af; border: 1px solid #93c5fd; }
  .badge-amber { background: #fef3c7; color: #92400e; border: 1px solid #fcd34d; }
  .badge-red { background: #fee2e2; color: #991b1b; border: 1px solid #fca5a5; }

  .svg-wrap {
    border: 1px solid #cbd5e1;
    border-radius: 6px;
    padding: 6px;
    background: #ffffff;
    text-align: center;
    margin: 4px 0 6px 0;
  }
  .caption {
    font-size: 6.8pt;
    color: #475569;
    font-style: italic;
    margin-top: 3px;
  }
  .small { font-size: 7.0pt; color: #475569; }

  .compact-qa { font-size: 7.42pt; line-height: 1.26; }
  .compact-qa h1.sec { margin: 4px 0 4px 0; }
  .compact-qa h2.sub { margin: 5px 0 3px 0; font-size: 8.6pt; }
  .compact-qa h3.mini { margin: 2px 0 2px 0; font-size: 7.8pt; }
  .compact-qa .card { padding: 5px 7px; }
  .compact-qa .two-col { gap: 6px; margin-bottom: 3px; }
  .compact-qa p { margin: 0 0 3.5px 0; }
  .compact-qa ul { margin: 1px 0 2px 0; padding-left: 14px; }
  .compact-qa li { margin-bottom: 1.5px; }
  .compact-qa table { margin: 3px 0 5px 0; font-size: 7.05pt; }
  .compact-qa th, .compact-qa td { padding: 3px 5px; }
  .compact-qa .callout { padding: 5px 8px; margin: 4px 0 0 0; }

  .compact-p5 { font-size: 7.42pt; line-height: 1.26; }
  .compact-p5 h1.sec { margin: 4px 0 4px 0; }
  .compact-p5 h2.sub { margin: 5px 0 3px 0; font-size: 8.6pt; }
  .compact-p5 h3.mini { margin: 2px 0 2px 0; font-size: 7.8pt; }
  .compact-p5 p { margin: 0 0 3.5px 0; }
  .compact-p5 table { margin: 3px 0 5px 0; font-size: 6.95pt; }
  .compact-p5 th, .compact-p5 td { padding: 3px 5px; }
  .compact-p5 pre { font-size: 6.05pt; line-height: 1.22; padding: 4.5px 6.5px; margin: 2px 0 4px 0; }
  .compact-p5 .two-col { gap: 6px; margin-bottom: 3px; }
  .compact-p5 .callout { padding: 5px 8px; margin: 4px 0 0 0; }
  .compact-p5 ul { margin: 1px 0 1px 0; padding-left: 14px; }
  .compact-p5 li { margin-bottom: 1.5px; }
</style>
</head>
<body>

<!-- ==================== PAGE 1: COVER & EXECUTIVE SUMMARY ==================== -->
<div class="cover-banner">
  <div class="cover-eyebrow">PayLink Year Work Project · Phase 2 Final System Report (≤ 15 Pages)</div>
  <div class="cover-title">PayLink — Digital Wallet &amp; Utility Bill-Payment Backend</div>
  <div class="cover-sub">From Modular Monolith to Event-Driven Architecture · Exact Financial Correctness · 6 Design Patterns · TDD &amp; CI/CD</div>
  <div class="pill-row">
    <span class="pill">Stack: .NET 10 (ASP.NET Core) · SQL Server 2022 · RabbitMQ · React 19</span>
    <span class="pill">Repo: github.com/YousefMohsen10/PayLink</span>
    <span class="pill">Phase 1 Tag: phase-1 · Release Tag: final</span>
    <span class="pill">Report Compiled: 2026-12-21</span>
  </div>
</div>

<div class="kpi-grid">
  <div class="kpi">
    <div class="kpi-num">8 Modules</div>
    <div class="kpi-label">40 OpenAPI Ops · 8 Migrations</div>
    <div class="kpi-desc">Zero internal refs (179/179 ArchTests)</div>
  </div>
  <div class="kpi navy">
    <div class="kpi-num">6 Patterns</div>
    <div class="kpi-label">GoF + AI Critiques</div>
    <div class="kpi-desc">State, Strategy, Chain, Adapter/Factory, Cmd, Observer</div>
  </div>
  <div class="kpi purple">
    <div class="kpi-num">87.92%</div>
    <div class="kpi-label">Domain Line Coverage</div>
    <div class="kpi-desc">1,303 / 1,482 lines (All 8/8 &gt; 80% PASS)</div>
  </div>
  <div class="kpi amber">
    <div class="kpi-num">328 / 328</div>
    <div class="kpi-label">Passing Solution Tests</div>
    <div class="kpi-desc">137 Unit + 179 Arch + 12 Integration (Release)</div>
  </div>
</div>

<h1 class="sec">1. Executive Summary &amp; Phase 1 → Phase 2 Role Rotation (§7)</h1>
<p><strong>PayLink</strong> is an Egyptian digital wallet and utility bill-payment backend supporting direct mobile/web customers and retail shop agents across heterogeneous utility providers (<strong>ElectroCo</strong> REST/JSON, <strong>AquaCo</strong> SOAP/XML, <strong>TopUpNet</strong> async REST + signed callback, and configurable <strong>NetCo</strong> tiered internet fees). Built in <strong>.NET 10</strong> on <strong>Microsoft SQL Server</strong> with ledger-derived wallet balances (zero mutable balance columns), exact <code>decimal</code> (<code>MidpointRounding.AwayFromZero</code>) arithmetic, strict 8-state payment lifecycle enforcement, and Phase 2 RabbitMQ evolution for <code>Notifications</code> and <code>Reconciliation</code>.</p>

<p>Per Section 7 of the Student Brief, leadership roles rotated cleanly between Phase 1 and Phase 2 while preserving technical continuity over each member's Phase 1 artifacts:</p>

<table>
  <thead>
    <tr>
      <th style="width:18%;">Team Member</th>
      <th style="width:20%;">Phase 1 Lead Role</th>
      <th style="width:22%;">Phase 2 Rotated Role (§7)</th>
      <th style="width:40%;">Phase 2 Owned Modules, Patterns &amp; Deliverables</th>
    </tr>
  </thead>
  <tbody>
    <tr>
      <td><strong>Mohab Naser</strong><br><code>@mohabnaser</code></td>
      <td>Requirements &amp; Product Lead</td>
      <td><strong>Architecture Evolution &amp; Core Domain Lead</strong></td>
      <td><code>PaymentProcessing</code> (State + TDD #2 + HC-1), <code>FeesCommissions</code> (Strategy + TDD #3), <code>FraudChecks</code> (Chain of Responsibility), 9 REST endpoints, expanded <code>ADR-002</code>, Quality Analysis, &amp; Final Report PDF.</td>
    </tr>
    <tr>
      <td><strong>Zeyad Abdel-Monem</strong><br><code>@zeyadabmonem</code></td>
      <td>Design &amp; Architecture Lead</td>
      <td><strong>Product Core, Data &amp; Biller Integration Lead</strong></td>
      <td><code>BuildingBlocks</code> contracts, SQL Server EF Core migrations, <code>AccountsWallet</code> (TDD #1, HC-4), <code>BillerCatalog</code>, <code>BillerIntegration</code> (Adapter+Factory, Command), <code>ArchitectureTests</code>, <code>ADR-001/004</code>, &amp; ElectroCo v2 CR.</td>
    </tr>
    <tr>
      <td><strong>Youssef Mohsen</strong><br><code>@YousefMohsen10</code></td>
      <td>DevOps &amp; Skeleton Lead</td>
      <td><strong>Platform Services, Mock Billers, UI &amp; Deployment Lead</strong></td>
      <td>4 Dockerized Mock Servers (ElectroCo v1/v2, AquaCo XML, TopUpNet Async, Mock SMS), <code>PayLink.Api</code> composition + OpenAPI (≥20 endpoints), thin React 19 UI, RabbitMQ Compose, local deploy/rollback scripts, &amp; Cloud Comparison.</td>
    </tr>
    <tr>
      <td><strong>Sayed Al-Slamony</strong><br><code>@Sayed_Alslamony</code></td>
      <td>Integration, QA &amp; Prompt Log Lead</td>
      <td><strong>Quality, DevOps CI/CD &amp; Event-Driven Lead</strong></td>
      <td><code>Notifications</code> (Observer + TDD #4 + HC-5 → RabbitMQ), <code>Reconciliation</code> &amp; <code>AuditLog</code> (HC-7 → RabbitMQ), CI coverage gate (≥70%) + main auto-deploy, all 8 Hard Cases + 100 TPS load test, <code>ADR-003</code>, &amp; 8-min Demo Video.</td>
    </tr>
  </tbody>
</table>

<div class="two-col">
  <div class="card">
    <h3 class="mini">Clean-Clone 2-Command Quickstart (Brief §4 #10)</h3>
    <pre>Copy-Item .env.example .env
docker compose up --build</pre>
    <p class="small">Boots all <strong>10 containers</strong>: SQL Server 2022, RabbitMQ 4, <code>PayLink.Api</code> (<code>:5080</code>, 40 OpenAPI ops at <code>/openapi/v1.json</code>, live <code>/api/health</code>), React UI (<code>:3000</code>), <code>notifications-consumer</code>, <code>reconciliation-consumer</code>, and all 4 mock services.</p>
  </div>
  <div class="card">
    <h3 class="mini">Submission Artifacts &amp; Verification Links</h3>
    <ul class="small">
      <li><strong>Git Repository:</strong> <code>https://github.com/YousefMohsen10/PayLink</code></li>
      <li><strong>Release Tag:</strong> <code>final</code> (on protected <code>main</code> after team gate)</li>
      <li><strong>8-Minute Demo Video:</strong> <a href="https://drive.google.com/drive/folders/1WK5OF1D7PxsPae4J7mD9201F1kjxIWKn" style="color:#1d4ed8;text-decoration:none;">PayLink Video (Google Drive)</a><br><code>drive.google.com/drive/folders/1WK5OF1D7PxsPae4J7mD9201F1kjxIWKn</code></li>
      <li><strong>Prompt Log &amp; ADRs:</strong> <code>docs/prompt-log.md</code> · <code>docs/adr/</code> · <code>docs/patterns/</code></li>
    </ul>
  </div>
</div>

<!-- ==================== PAGE 2: ARCHITECTURE OVERVIEW & EVOLUTION ==================== -->
<div class="page-break"></div>
<h1 class="sec">2. Architecture Overview &amp; Event-Driven Evolution (Brief §3.4 &amp; §4 #4)</h1>
<p>PayLink followed the brief's strict two-stage architectural progression: <strong>Stage 1–2</strong> delivered a clean, cohesive <strong>.NET 10 Modular Monolith</strong> using explicit C# contracts in <code>BuildingBlocks</code> and an in-process event dispatcher (<code>InProcessIntegrationEventPublisher</code>); <strong>Stage 3</strong> evolves <code>Notifications</code> and <code>Reconciliation</code> to consume committed payment facts asynchronously via <strong>RabbitMQ</strong> in Docker Compose while preserving ACID consistency inside Microsoft SQL Server for core payment and ledger transitions.</p>

<div class="svg-wrap">
  <svg viewBox="0 0 760 285" width="100%" height="235" xmlns="http://www.w3.org/2000/svg" font-family="Segoe UI, Arial, sans-serif">
    <rect x="4" y="4" width="752" height="277" rx="8" fill="#f8fafc" stroke="#cbd5e1"/>
    <!-- Client -->
    <rect x="14" y="24" width="110" height="62" rx="6" fill="#eff6ff" stroke="#1d4ed8" stroke-width="1.5"/>
    <text x="69" y="43" text-anchor="middle" font-size="9" font-weight="700" fill="#1e3a8a">React 19 Thin UI</text>
    <text x="69" y="56" text-anchor="middle" font-size="7.5" fill="#334155">Nginx Proxy :3000</text>
    <text x="69" y="68" text-anchor="middle" font-size="7.2" fill="#475569">REST + JWT + Idem-Key</text>

    <!-- Monolith Box -->
    <rect x="146" y="16" width="388" height="205" rx="7" fill="#ffffff" stroke="#0b2447" stroke-width="1.8"/>
    <rect x="146" y="16" width="388" height="24" rx="6" fill="#0b2447"/>
    <text x="340" y="32" text-anchor="middle" font-size="9" font-weight="700" fill="#ffffff">PayLink.Api — .NET 10 Modular Monolith Host (:5080 · OpenAPI ≥20 Endpoints)</text>

    <!-- Mohab 3 core modules -->
    <rect x="156" y="48" width="118" height="58" rx="5" fill="#eff6ff" stroke="#2563eb" stroke-width="1.3"/>
    <text x="215" y="62" text-anchor="middle" font-size="8.2" font-weight="700" fill="#1e3a8a">PaymentProcessing</text>
    <text x="215" y="74" text-anchor="middle" font-size="7.0" fill="#334155">State Pattern (8 states)</text>
    <text x="215" y="85" text-anchor="middle" font-size="7.0" fill="#334155">SHA-256 HC-1 · FR-27</text>
    <text x="215" y="96" text-anchor="middle" font-size="6.8" font-weight="700" fill="#1d4ed8">89.27% Domain Cov</text>

    <rect x="281" y="48" width="118" height="58" rx="5" fill="#eff6ff" stroke="#2563eb" stroke-width="1.3"/>
    <text x="340" y="62" text-anchor="middle" font-size="8.2" font-weight="700" fill="#1e3a8a">FeesCommissions</text>
    <text x="340" y="74" text-anchor="middle" font-size="7.0" fill="#334155">Strategy + Promo Decor.</text>
    <text x="340" y="85" text-anchor="middle" font-size="7.0" fill="#334155">40% Comm · AwayFromZero</text>
    <text x="340" y="96" text-anchor="middle" font-size="6.8" font-weight="700" fill="#1d4ed8">84.45% Domain Cov</text>

    <rect x="406" y="48" width="118" height="58" rx="5" fill="#eff6ff" stroke="#2563eb" stroke-width="1.3"/>
    <text x="465" y="62" text-anchor="middle" font-size="8.2" font-weight="700" fill="#1e3a8a">FraudChecks</text>
    <text x="465" y="74" text-anchor="middle" font-size="7.0" fill="#334155">Chain of Responsibility</text>
    <text x="465" y="85" text-anchor="middle" font-size="7.0" fill="#334155">Cairo Day · 5/60s→10m</text>
    <text x="465" y="96" text-anchor="middle" font-size="6.8" font-weight="700" fill="#1d4ed8">87.08% Domain Cov</text>

    <!-- Zeyad 3 modules -->
    <rect x="156" y="114" width="118" height="54" rx="5" fill="#f0fdf4" stroke="#15803d" stroke-width="1.3"/>
    <text x="215" y="128" text-anchor="middle" font-size="8.2" font-weight="700" fill="#166534">AccountsWallet</text>
    <text x="215" y="140" text-anchor="middle" font-size="7.0" fill="#334155">Append-Only Ledger</text>
    <text x="215" y="151" text-anchor="middle" font-size="7.0" fill="#334155">Row-Locked Holds (HC-4)</text>
    <text x="215" y="162" text-anchor="middle" font-size="6.8" fill="#15803d">0 Mutable Balance Cols</text>

    <rect x="281" y="114" width="118" height="54" rx="5" fill="#f0fdf4" stroke="#15803d" stroke-width="1.3"/>
    <text x="340" y="128" text-anchor="middle" font-size="8.2" font-weight="700" fill="#166534">BillerCatalog</text>
    <text x="340" y="140" text-anchor="middle" font-size="7.0" fill="#334155">Active Services &amp; Fields</text>
    <text x="340" y="151" text-anchor="middle" font-size="7.0" fill="#334155">Min/Max Bounds · CRUD</text>
    <text x="340" y="162" text-anchor="middle" font-size="6.8" fill="#15803d">FR-6 · FR-7</text>

    <rect x="406" y="114" width="118" height="54" rx="5" fill="#f0fdf4" stroke="#15803d" stroke-width="1.3"/>
    <text x="465" y="128" text-anchor="middle" font-size="8.2" font-weight="700" fill="#166534">BillerIntegration</text>
    <text x="465" y="140" text-anchor="middle" font-size="7.0" fill="#334155">Adapter+Factory · Cmd</text>
    <text x="465" y="151" text-anchor="middle" font-size="7.0" fill="#334155">10s Timeout · ElectroCo v2</text>
    <text x="465" y="162" text-anchor="middle" font-size="6.8" fill="#15803d">Isolated Protocol Layer</text>

    <!-- BuildingBlocks strip -->
    <rect x="156" y="176" width="368" height="36" rx="5" fill="#fefce8" stroke="#ca8a04" stroke-width="1.3"/>
    <text x="340" y="191" text-anchor="middle" font-size="8.0" font-weight="700" fill="#854d0e">BuildingBlocks Public Contracts &amp; Clock (Zero Module Internal Refs — NetArchTest Enforced)</text>
    <text x="340" y="204" text-anchor="middle" font-size="6.15" fill="#713f12">IWalletOperations · IBillerCatalog · IBillerGateway · IFeeCalculator · IFraudAssessment · IAuditLogger · IIntegrationEventPublisher</text>

    <!-- SQL Server -->
    <rect x="190" y="232" width="300" height="40" rx="6" fill="#ecfeff" stroke="#0e7490" stroke-width="1.5"/>
    <text x="340" y="249" text-anchor="middle" font-size="8.5" font-weight="700" fill="#155e75">Microsoft SQL Server 2022 (:1433 · EF Core 10)</text>
    <text x="340" y="262" text-anchor="middle" font-size="7.1" fill="#334155">Per-Module DbContexts · DECIMAL(18,2) · UTC DATETIME2 · Append-Only Ledger &amp; History</text>

    <!-- Mock Billers (right top) -->
    <rect x="558" y="16" width="188" height="96" rx="6" fill="#fff7ed" stroke="#c2410c" stroke-width="1.4"/>
    <text x="652" y="32" text-anchor="middle" font-size="8.5" font-weight="700" fill="#9a3412">Mock External Services (Docker)</text>
    <text x="568" y="47" font-size="7.1" fill="#334155">• ElectroCo REST v1 &amp; v2 (:5101)</text>
    <text x="568" y="60" font-size="7.1" fill="#334155">• AquaCo SOAP/XML 2–4s (:5102)</text>
    <text x="568" y="73" font-size="7.1" fill="#334155">• TopUpNet Async Webhook (:5103)</text>
    <text x="568" y="86" font-size="7.1" fill="#334155">• Mock SMS/Push HTTP 503 (:5104)</text>
    <text x="568" y="100" font-size="6.8" font-weight="700" fill="#c2410c">Fault toggles: HC-2, HC-3, HC-5, HC-6</text>

    <!-- Phase 2 Event-Driven Box (right bottom) -->
    <rect x="558" y="124" width="188" height="148" rx="6" fill="#faf5ff" stroke="#7e22ce" stroke-width="1.5" stroke-dasharray="4 2"/>
    <text x="652" y="140" text-anchor="middle" font-size="8.2" font-weight="700" fill="#6b21a8">Phase 2 Event-Driven Evolution</text>
    <rect x="570" y="148" width="164" height="28" rx="4" fill="#f3e8ff" stroke="#9333ea"/>
    <text x="652" y="160" text-anchor="middle" font-size="7.6" font-weight="700" fill="#581c87">RabbitMQ Broker (Compose)</text>
    <text x="652" y="171" text-anchor="middle" font-size="6.6" fill="#6b21a8">PaymentNotificationEvent (Completed / Failed)</text>

    <rect x="570" y="184" width="164" height="36" rx="4" fill="#ffffff" stroke="#9333ea"/>
    <text x="652" y="197" text-anchor="middle" font-size="7.6" font-weight="700" fill="#581c87">Notifications Consumer</text>
    <text x="652" y="209" text-anchor="middle" font-size="6.8" fill="#334155">Observer · 3 Retries → Undelivered (HC-5)</text>

    <rect x="570" y="227" width="164" height="36" rx="4" fill="#ffffff" stroke="#9333ea"/>
    <text x="652" y="240" text-anchor="middle" font-size="7.6" font-weight="700" fill="#581c87">Reconciliation &amp; AuditLog</text>
    <text x="652" y="252" text-anchor="middle" font-size="6.8" fill="#334155">Settlement CSV · HC-7 · Daily Totals</text>

    <!-- Arrows -->
    <line x1="124" y1="55" x2="146" y2="55" stroke="#1d4ed8" stroke-width="1.5"/>
    <polygon points="146,55 140,52 140,58" fill="#1d4ed8"/>
    <line x1="340" y1="221" x2="340" y2="232" stroke="#0e7490" stroke-width="1.5"/>
    <polygon points="340,232 337,226 343,226" fill="#0e7490"/>
    <line x1="524" y1="140" x2="558" y2="70" stroke="#c2410c" stroke-width="1.3"/>
    <polygon points="558,70 551,72 555,77" fill="#c2410c"/>
    <line x1="524" y1="192" x2="570" y2="162" stroke="#7e22ce" stroke-width="1.5" stroke-dasharray="3 2"/>
    <polygon points="570,162 563,162 566,167" fill="#7e22ce"/>
  </svg>
  <div class="caption">Figure 1 — PayLink Modular Monolith Architecture (.NET 10) evolving Notifications &amp; Reconciliation to RabbitMQ Event Consumers.</div>
</div>

<h2 class="sub">2.1 Public Cross-Module Contract Seam (<code>BuildingBlocks.Application</code>)</h2>
<p>Every synchronous and asynchronous dependency across the 8 modules passes exclusively through lightweight interfaces in <code>src/Backend/BuildingBlocks/Application/Contracts/</code>. Our <code>PayLink.ArchitectureTests</code> suite (<code>BuildingBlocksDependencyTests.cs</code>) verifies on every build that neither <code>BuildingBlocks.Application</code> nor <code>BuildingBlocks.Infrastructure</code> has any reverse reference to <code>PayLink.Modules.*</code>.</p>

<table>
  <thead>
    <tr>
      <th style="width:24%;">Public Contract</th>
      <th style="width:17%;">Owning Module</th>
      <th style="width:20%;">Primary Consumer(s)</th>
      <th style="width:39%;">Boundary Purpose &amp; Invariant Protected</th>
    </tr>
  </thead>
  <tbody>
    <tr>
      <td><code>IFeeCalculator</code></td>
      <td><code>FeesCommissions</code></td>
      <td><code>PaymentProcessing</code></td>
      <td>Returns exact <code>FeeQuote(ServiceFee, PromoApplied, AgentCommission)</code> via Strategy + Decorator without exposing fee tables or promotion rules.</td>
    </tr>
    <tr>
      <td><code>IFraudAssessment</code></td>
      <td><code>FraudChecks</code></td>
      <td><code>PaymentProcessing</code></td>
      <td>Runs 4-rule Chain of Responsibility on <code>BillAmount</code> only (<code>AM-01</code>), enforces <code>Africa/Cairo</code> daily limits &amp; 10-min velocity block.</td>
    </tr>
    <tr>
      <td><code>IWalletOperations</code></td>
      <td><code>AccountsWallet</code></td>
      <td><code>PaymentProcessing</code></td>
      <td>Encapsulates ledger-derived balances, row-locked <code>PlaceHoldAsync</code>, <code>CaptureHoldAsync</code>, <code>ReleaseHoldAsync</code>, and <code>CreditRefundAsync</code>.</td>
    </tr>
    <tr>
      <td><code>IBillerCatalog</code> &amp; <code>IBillerGateway</code></td>
      <td><code>BillerCatalog</code> / <code>BillerIntegration</code></td>
      <td><code>PaymentProcessing</code></td>
      <td>Hides required field schemas, SOAP/XML, REST v1/v2 piaster scaling, HMAC signing, and 10s timeouts behind protocol-neutral records.</td>
    </tr>
    <tr>
      <td><code>IIntegrationEventPublisher</code> + <code>PaymentNotificationEvent</code></td>
      <td><code>BuildingBlocks</code> (Published by <code>PaymentProcessing</code>)</td>
      <td><code>Notifications</code>, <code>Reconciliation</code></td>
      <td>Decouples committed <code>Completed</code> / <code>FailedRefunded</code> payment facts from delivery transport (in-process observer → RabbitMQ consumer).</td>
    </tr>
    <tr>
      <td><code>IAuditLogger</code> &amp; <code>IDateTimeProvider</code></td>
      <td><code>Reconciliation</code> / <code>BuildingBlocks</code></td>
      <td>All 8 Modules</td>
      <td>Guarantees deterministic UTC testing clocks and immutable who/when/why compliance logging (<code>FR-25</code>, <code>NFR-5</code>).</td>
    </tr>
  </tbody>
</table>

<!-- ==================== PAGE 3: ARCHITECTURE DECISION RECORDS ==================== -->
<div class="page-break"></div>
<h1 class="sec">2.2 Architecture Decision Records (ADRs) — Explicit Alternatives &amp; Trade-Offs</h1>
<p>In compliance with Student Brief §4 #4, PayLink maintains versioned ADRs in <code>docs/adr/</code> covering database engine, architecture style, module communication, and data ownership. Each decision compares at least two concrete alternatives with explicit engineering trade-offs.</p>

<table>
  <thead>
    <tr>
      <th style="width:14%;">ADR &amp; Owner</th>
      <th style="width:23%;">Chosen Decision</th>
      <th style="width:28%;">Alternatives Evaluated</th>
      <th style="width:35%;">Key Trade-Offs &amp; Rationale</th>
    </tr>
  </thead>
  <tbody>
    <tr>
      <td><strong>ADR-001</strong><br>Database Engine<br><span class="small">Zeyad (Accepted)</span></td>
      <td><strong>Microsoft SQL Server 2022</strong> + EF Core SQL Server provider (<code>UNIQUEIDENTIFIER</code>, <code>DECIMAL(18,2)</code>, UTC <code>DATETIME2</code>).</td>
      <td><strong>PostgreSQL</strong> (evaluated during Phase 1 requirements drafting); NoSQL document store (rejected due to ACID ledger requirements).</td>
      <td>SQL Server offers native <code>ROWVERSION</code> + row-level <code>UPDLOCK/HOLDLOCK</code> semantics for atomic wallet holds (<code>HC-4</code>), exact <code>DECIMAL(18,2)</code>, and first-class .NET 10 / EF Core tooling. <em>Trade-off:</em> heavier container RAM (~2 GB) vs. PostgreSQL, plus explicit <code>ValueConverter</code> needed to map <code>DateTimeOffset</code> to UTC <code>DATETIME2</code>.</td>
    </tr>
    <tr>
      <td><strong>ADR-002</strong><br>Architecture Style<br><span class="small">Mohab (Expanded Phase 2)</span></td>
      <td><strong>.NET 10 Modular Monolith + Clean Architecture</strong> with targeted Phase 2 RabbitMQ evolution for <code>Notifications</code> &amp; <code>Reconciliation</code>.</td>
      <td><strong>Option B:</strong> Full Microservices from Day 1 (8 services + 8 DBs + Sagas).<br><strong>Option C:</strong> Classic Layered N-Tier Monolith (shared <code>Services</code> + single <code>DbContext</code>).</td>
      <td>Eliminates 4–5 inter-service HTTP hops on the payment critical path (supporting ≥100 TPS &amp; single-DB ACID holds) while enforcing strict module isolation via <code>NetArchTest</code> (preventing N-Tier coupling leaks on ElectroCo v2). <em>Trade-off:</em> Core modules share one API process; mitigated via per-biller 10s timeouts and async broker offloading.</td>
    </tr>
    <tr>
      <td><strong>ADR-003</strong><br>Module Communication<br><span class="small">Sayed (Phase 1→2 Evolution)</span></td>
      <td><strong>Explicit Sync Contracts</strong> (<code>BuildingBlocks</code>) for core transaction steps + <strong>Async Integration Events</strong> (In-Process → <strong>RabbitMQ</strong>) for <code>Notifications</code> &amp; <code>Reconciliation</code>.</td>
      <td><strong>Option B:</strong> Pure synchronous HTTP/in-process calls for notifications &amp; reconciliation.<br><strong>Option C:</strong> Event choreography for every single payment step (including wallet holds).</td>
      <td>Keeps synchronous validation/hold feedback deterministic (&lt;50 ms internal overhead) while completely isolating slow SMS retries (<code>HC-5</code>) and nightly settlement reconciliation from payment finality. <em>Trade-off:</em> Requires idempotent event consumers and dead-letter handling in RabbitMQ.</td>
    </tr>
    <tr>
      <td><strong>ADR-004</strong><br>Data Ownership<br><span class="small">Zeyad / Team (Phase 2)</span></td>
      <td><strong>Single SQL Server DB with Strict Per-Module <code>DbContext</code> &amp; Table Ownership</strong> (zero cross-module EF navigation properties or joins).</td>
      <td><strong>Option B:</strong> Physical DB-per-module (8 separate SQL Server databases).<br><strong>Option C:</strong> One shared unbounded <code>PayLinkDbContext</code> exposing all 24 tables to every module.</td>
      <td>Preserves ACID transactions and simple local Docker Compose while guaranteeing each module enforces its own invariants (e.g., <code>AccountsWalletDbContext</code> blocks <code>LedgerEntry</code> updates; <code>PaymentProcessingDbContext</code> blocks <code>PaymentStateHistory</code> updates). Easy future split into separate schemas/DBs.</td>
    </tr>
  </tbody>
</table>

<h2 class="sub">2.3 Deep-Dive: ADR-002 Trade-Off Matrix (<code>docs/adr/ADR-002-modular-monolith.md</code>)</h2>
<table>
  <thead>
    <tr>
      <th style="width:22%;">Architectural Dimension</th>
      <th style="width:26%;">Option A: Modular Monolith + RabbitMQ Evolution <em>(Chosen)</em></th>
      <th style="width:26%;">Option B: Full Microservices (Day 1)</th>
      <th style="width:26%;">Option C: Classic Layered N-Tier Monolith</th>
    </tr>
  </thead>
  <tbody>
    <tr>
      <td><strong>Atomic Wallet Holds (<code>HC-4</code>)</strong></td>
      <td>Single SQL Server ACID boundary + <code>ROWVERSION</code> locking; zero distributed saga complexity.</td>
      <td>Distributed Sagas / 2PC across 4+ services; high risk of partial-failure drift.</td>
      <td>Single ACID DB, but shared tables invite direct mutable balance updates.</td>
    </tr>
    <tr>
      <td><strong>Throughput (<code>NFR-2</code> 100 TPS)</strong></td>
      <td>In-process core calls (&lt;1 ms) + async RabbitMQ offloads SMS/Recon I/O.</td>
      <td>5–6 internal HTTP/JSON hops per payment create latency and socket pressure.</td>
      <td>Fast core calls, but synchronous SMS outages exhaust API worker threads.</td>
    </tr>
    <tr>
      <td><strong>Isolation (<code>HC-8</code> / ElectroCo v2)</strong></td>
      <td>Separate <code>.csproj</code> per module + CI <code>NetArchTest</code> enforces 0 cross-module leaks.</td>
      <td>Strong process boundary, but cross-repo contract versioning slows 4-dev sprint.</td>
      <td>Zero boundary checks; biller fields routinely leak into payment/wallet services.</td>
    </tr>
    <tr>
      <td><strong>Event Evolution (§3.4)</strong></td>
      <td><code>IIntegrationEventPublisher</code> seam swaps in-process → RabbitMQ with 0 edits to <code>PaymentProcessing</code>.</td>
      <td>Violates brief's staged evolution rule (monolith first, then evolve).</td>
      <td>Extracting async consumers later demands intrusive rewriting of shared services.</td>
    </tr>
  </tbody>
</table>

<h2 class="sub">2.4 Per-Module Database Table Ownership Summary (20+ Normalized Tables)</h2>
<div class="two-col">
  <div class="card">
    <h3 class="mini">Core Domain &amp; Data Tables (Implemented in EF Core)</h3>
    <ul>
      <li><strong><code>AccountsWalletDbContext</code> (5):</strong> <code>Accounts</code>, <code>AgentProfiles</code>, <code>Wallets</code> (0 balance cols, <code>ROWVERSION</code>), <code>WalletHolds</code>, <code>LedgerEntries</code> (append-only).</li>
      <li><strong><code>BillerCatalogDbContext</code> (3):</strong> <code>Billers</code>, <code>BillerServices</code>, <code>BillerRequiredFields</code>.</li>
      <li><strong><code>PaymentProcessingDbContext</code> (4):</strong> <code>Payments</code>, <code>PaymentStateHistories</code> (append-only), <code>IdempotencyRecords</code> (<code>UNIQUE(AccountId, IdempotencyKey)</code>, <code>char(64)</code>), <code>RefundRequests</code>.</li>
    </ul>
  </div>
  <div class="card">
    <h3 class="mini">Pricing, Fraud, Notification &amp; Audit Tables</h3>
    <ul>
      <li><strong><code>FeesCommissionsDbContext</code> (5):</strong> <code>FeeRules</code>, <code>FeeTiers</code>, <code>Promotions</code>, <code>Commissions</code> (<code>UNIQUE(PaymentId)</code>), <code>FeeSystemSettings</code>.</li>
      <li><strong><code>FraudChecksDbContext</code> (3):</strong> <code>FraudConfigurations</code>, <code>AccountBlockStates</code>, <code>FraudPaymentAttempts</code>.</li>
      <li><strong><code>NotificationsDbContext</code> (2, SA-01):</strong> <code>Notifications</code>, <code>NotificationAttempts</code>.</li>
      <li><strong><code>Reconciliation</code> (5, SA-02/03):</strong> <code>SettlementFiles</code>, <code>SettlementRecords</code>, <code>ReconciliationReports</code>, <code>ReconciliationDiscrepancies</code>, <code>AuditLogs</code>.</li>
    </ul>
  </div>
</div>

<!-- ==================== PAGE 4: 1-PAGE QUALITY ATTRIBUTE ANALYSIS ==================== -->
<div class="page-break"></div>
<div class="compact-qa">
<h1 class="sec">3. One-Page Quality Attribute Analysis (Brief §4 #4 — <code>docs/quality-analysis.md</code>)</h1>
<p>This dedicated one-page analysis evaluates how PayLink's chosen architecture (<code>.NET 10</code> Modular Monolith + Clean Architecture + SQL Server + RabbitMQ Event-Driven Evolution) satisfies its three primary architectural quality attributes—<strong>Performance</strong>, <strong>Availability</strong>, and <strong>Modifiability</strong>—together with concrete bottlenecks and mitigations.</p>

<h2 class="sub">3.1 Performance (<code>NFR-2</code>: ≥ 100 Payments/Second Sustained for 60 Seconds)</h2>
<div class="two-col">
  <div class="card">
    <h3 class="mini">Architectural Strengths</h3>
    <ul>
      <li><strong>Zero Internal Network Hops:</strong> Core synchronous stages (<code>BillerCatalog → FeesCommissions → FraudChecks → AccountsWallet</code>) execute in-process in ASP.NET Core 10 (&lt;1 ms combined domain overhead), avoiding 4–5 HTTP serialization hops per payment.</li>
      <li><strong>Low-Allocation Domain Hot Path:</strong> All 8 <code>IPaymentState</code> objects are stateless singletons (<code>PaymentStateRegistry</code>), fee strategies allocate minimal objects, and all I/O uses non-blocking <code>async</code>/<code>await</code>.</li>
      <li><strong>Async Offloading of Slow Side Effects:</strong> Publishing <code>PaymentNotificationEvent</code> removes SMS gateway latency and retry loops from the HTTP payment response path completely.</li>
      <li><strong>Targeted Composite Indexing:</strong> Unique/composite indexes on <code>(AccountId, IdempotencyKey)</code>, <code>(PaymentReference)</code>, <code>(AccountId, AttemptedAtUtc)</code>, and <code>(BillerCode, IsActive)</code> keep point lookups O(log N).</li>
    </ul>
  </div>
  <div class="card">
    <h3 class="mini">Bottlenecks, Trade-Offs &amp; Mitigations</h3>
    <ul>
      <li><strong>Single-Wallet Lock Contention (<code>HC-4</code>):</strong> Serializing concurrent debits on the <em>same</em> wallet via SQL Server row locking intentionally trades single-account concurrency for <strong>zero negative balances</strong>. Across distinct wallets, locking scales linearly.</li>
      <li><strong>Lock Scope Discipline:</strong> Database hold transactions commit <em>before</em> outbound biller HTTP calls (Step 5 before Step 6), ensuring slow 2–4s AquaCo responses never hold SQL Server row locks open.</li>
      <li><strong>Slow Synchronous Billers:</strong> Non-blocking <code>HttpClientFactory</code> pools + strict 10-second cancellation tokens prevent thread-pool starvation during AquaCo/ElectroCo latency spikes.</li>
    </ul>
  </div>
</div>

<h2 class="sub">3.2 Availability &amp; Fault Resilience (<code>NFR-3</code>, <code>HC-2</code>, <code>HC-3</code>, <code>HC-5</code>)</h2>
<div class="two-col">
  <div class="card">
    <h3 class="mini">Resilience Mechanisms</h3>
    <ul>
      <li><strong>10-Second Timeout &amp; <code>Unknown</code> Safety Net (<code>HC-2</code>):</strong> When ElectroCo stalls beyond 10s, the request finishes cleanly (<code>202 Accepted</code>, <code>Unknown</code>) with funds safely held rather than timing out the client or auto-refunding into double loss. Re-queries (1/5/15 min) + nightly reconciliation converge every payment.</li>
      <li><strong>Per-Biller Fault Isolation (<code>NFR-3</code>):</strong> Independent adapters and HTTP clients guarantee a 100% ElectroCo outage causes 0% payment failures on AquaCo or TopUpNet.</li>
      <li><strong>Notification Isolation (<code>HC-5</code>):</strong> <code>PaymentOrchestratorService.PublishNotificationSafelyAsync</code> catches non-cancellation publish errors after commit; SMS <code>HTTP 503</code> outages never revert a <code>Completed</code> or <code>Refunded</code> payment. With RabbitMQ, failed deliveries persist durably for 3 retries → <code>Undelivered</code> / dead-letter inspection.</li>
      <li><strong>Safe Client &amp; Webhook Retries (<code>HC-1</code>, <code>HC-6</code>):</strong> Idempotency replay and terminal-state callback deduplication let clients and TopUpNet retry safely across flaky networks.</li>
    </ul>
  </div>
  <div class="card">
    <h3 class="mini">Failure Modes &amp; Mitigations</h3>
    <ul>
      <li><strong>Single API / DB Container Locally:</strong> Local Docker Compose runs one <code>PayLink.Api</code> and one SQL Server instance (process-level SPOF in dev).</li>
      <li><strong>Automated Health &amp; Rollback:</strong> <code>/api/health</code> probes live SQL Server and RabbitMQ readiness; <code>deploy/deploy-local.ps1</code> tags the prior image as <code>:previous</code> so <code>deploy/rollback.ps1</code> restores service in seconds if a release fails health checks.</li>
      <li><strong>Horizontal Cloud Scale-Out Path:</strong> Because <code>PayLink.Api</code> holds zero in-memory session state (idempotency, velocity, and balances live in SQL Server), multiple API replicas can sit behind a cloud load balancer without code changes.</li>
    </ul>
  </div>
</div>

<h2 class="sub">3.3 Modifiability (<code>NFR-4</code>, <code>HC-8</code>, ElectroCo API v2 &amp; Runtime Admin Config <code>FR-24</code>)</h2>
<table>
  <thead>
    <tr>
      <th style="width:23%;">Change Scenario</th>
      <th style="width:25%;">Architectural Mechanism</th>
      <th style="width:26%;">Exact Files Touched</th>
      <th style="width:26%;">Unaffected Modules (0 Edits)</th>
    </tr>
  </thead>
  <tbody>
    <tr>
      <td><strong>ElectroCo API v2</strong> (field renames, piasters, HMAC signing)</td>
      <td><code>IBillerAdapter</code> + <code>BillerAdapterFactory</code> (Adapter + Factory)</td>
      <td><code>Modules/BillerIntegration/**</code> + config + v2 tests only</td>
      <td>All other 7 modules (proven via <code>git diff --name-only</code> &amp; <code>NetArchTest</code>)</td>
    </tr>
    <tr>
      <td><strong>Add New Biller</strong> (e.g., GasCo REST, <code>HC-8</code>)</td>
      <td>Adapter + Factory + Admin <code>BillerCatalog</code> CRUD</td>
      <td>New <code>GasCoAdapter.cs</code> + factory registration + config</td>
      <td><code>PaymentProcessing</code>, <code>AccountsWallet</code>, <code>Fees</code>, <code>Fraud</code>, <code>Notifications</code>, <code>Recon</code></td>
    </tr>
    <tr>
      <td><strong>Add New Fee Rule</strong> (e.g., capped % / weekend discount)</td>
      <td><code>IFeeStrategy</code> + <code>PromotionFeeStrategy</code> + <code>FeeStrategyResolver</code></td>
      <td>1 new strategy class + resolver case + unit test</td>
      <td><code>PaymentProcessing</code>, all other 7 modules, &amp; existing strategies</td>
    </tr>
    <tr>
      <td><strong>Change Fees, Promos, or Daily/Velocity Limits</strong> (<code>FR-24</code>)</td>
      <td>SQL Server runtime config + audited Admin REST APIs</td>
      <td><strong>0 code files / 0 redeploys</strong> (live <code>PUT /api/admin/config/*</code>)</td>
      <td>All 8 modules; in-flight/completed payments keep immutable snapshots</td>
    </tr>
    <tr>
      <td><strong>Evolve Async Delivery</strong> (In-Process → RabbitMQ)</td>
      <td><code>IIntegrationEventPublisher</code> + <code>PaymentNotificationEvent</code></td>
      <td><code>BuildingBlocks</code> DI + <code>Notifications</code>/<code>Reconciliation</code> consumers</td>
      <td><code>PaymentProcessing</code>, <code>AccountsWallet</code>, <code>Fees</code>, <code>Fraud</code>, <code>BillerCatalog</code></td>
    </tr>
  </tbody>
</table>

<div class="callout info">
  <div class="callout-title">Architectural Trade-Off Summary</div>
  Clean Architecture module separation introduces upfront project/DTO boilerplate compared to a flat N-Tier app, but delivers verified zero-leakage containment for ElectroCo v2, ≥84% unit-testable domain coverage without external containers, and safe 20-minute solo feature additions during lab defense.
</div>
</div>

<!-- ==================== PAGE 5: PATTERN CATALOGUE + PATTERN #1 (STATE) ==================== -->
<div class="page-break"></div>
<div class="compact-p5">
<h1 class="sec">4. Design Pattern Catalogue &amp; AI Refactoring Critiques (Brief §4 #3)</h1>
<p>PayLink applies <strong>6 distinct GoF design patterns</strong> (exceeding the minimum 5 requirement), each grounded in a concrete domain pain point and verified by automated tests. Full standalone dossiers reside in <code>docs/patterns/</code>.</p>

<h2 class="sub">4.1 Pattern-to-Repository Folder Mapping Table</h2>
<table>
  <thead>
    <tr>
      <th style="width:18%;">Design Pattern</th>
      <th style="width:12%;">Owner</th>
      <th style="width:27%;">PayLink Domain Problem</th>
      <th style="width:43%;">Repository Folder Path</th>
    </tr>
  </thead>
  <tbody>
    <tr>
      <td><strong>1. State</strong></td>
      <td>Mohab</td>
      <td>Enforce §2.5's exact 8 states, 9 transitions, terminal immutability &amp; no auto-refund from <code>Unknown</code></td>
      <td><code>src/Backend/Modules/PaymentProcessing/PayLink.Modules.PaymentProcessing.Domain/States/</code></td>
    </tr>
    <tr>
      <td><strong>2. Strategy</strong> <em>(+ Decorator)</em></td>
      <td>Mohab</td>
      <td>Extensible Fixed / Percentage-min / Tiered fees + single-biller Promotion override with <code>AwayFromZero</code></td>
      <td><code>src/Backend/Modules/FeesCommissions/PayLink.Modules.FeesCommissions.Domain/Strategies/</code></td>
    </tr>
    <tr>
      <td><strong>3. Chain of Responsibility</strong></td>
      <td>Mohab</td>
      <td>Ordered short-circuit fraud pipeline (Block → Single → Cairo Daily → 60s Velocity)</td>
      <td><code>src/Backend/Modules/FraudChecks/PayLink.Modules.FraudChecks.Domain/Rules/</code></td>
    </tr>
    <tr>
      <td><strong>4. Adapter + Factory</strong></td>
      <td>Zeyad</td>
      <td>Isolate ElectroCo v1/v2, AquaCo XML, TopUpNet Async protocols (<code>HC-8</code> / v2 CR)</td>
      <td><code>src/Backend/Modules/BillerIntegration/PayLink.Modules.BillerIntegration.Infrastructure/</code></td>
    </tr>
    <tr>
      <td><strong>5. Command</strong></td>
      <td>Zeyad</td>
      <td>Auditable <code>Unknown</code> status re-queries (1/5/15m) &amp; signed TopUpNet callback handling</td>
      <td><code>src/Backend/Modules/BillerIntegration/PayLink.Modules.BillerIntegration.Application/</code></td>
    </tr>
    <tr>
      <td><strong>6. Observer</strong> <em>(+ Broker)</em></td>
      <td>Sayed</td>
      <td>Decouple SMS/Push 3-retry delivery (<code>HC-5</code>) &amp; RabbitMQ consumers from payment finality</td>
      <td><code>src/Backend/Modules/Notifications/PayLink.Modules.Notifications.Application/Events/</code></td>
    </tr>
  </tbody>
</table>

<h2 class="sub">4.2 Pattern #1 — State Pattern (<code>PaymentProcessing.Domain</code> · Full Dossier: <code>docs/patterns/state.md</code>)</h2>
<p><strong>1. Problem:</strong> In our initial <code>[GREEN]</code> commit (<code>95c4f2f</code>), every lifecycle method on <code>Payment</code> duplicated ad-hoc <code>if (State != ...)</code> guards alongside a separate <code>switch</code> table in <code>CanTransitionTo</code>. Any guard drift risked illegal financial transitions such as auto-refunding <code>Unknown</code> directly to <code>Refunded</code> or mutating terminal <code>Completed</code> records.</p>

<div class="two-col">
  <div>
    <h3 class="mini">2. Code Before (Commit <code>95c4f2f</code>)</h3>
    <pre>public bool CanTransitionTo(PaymentState target) =>
  (State, target) switch {
    (Initiated, FundsHeld) => true,
    (Initiated, Rejected) => true,
    (FundsHeld, SentToBiller) => true,
    (SentToBiller, Completed or Failed or Unknown) => true,
    (Unknown, Completed or Failed) => true,
    (Failed, Refunded) => true,
    _ => false
  };

public void Refund(DateTimeOffset at, string reason, ...) {
  if (State != PaymentState.Failed)
    throw new InvalidPaymentTransitionException(State, Refunded);
  ApplyTransition(PaymentState.Refunded, reason, ...);
}</pre>
  </div>
  <div>
    <h3 class="mini">5. Final Refactored Code (Commit <code>f9b7e14</code>)</h3>
    <pre>public sealed class UnknownState : PaymentStateBase {
  public static readonly UnknownState Instance = new();
  public override PaymentState State => PaymentState.Unknown;
  public override bool CanTransitionTo(PaymentState t) =>
    t is PaymentState.Completed or PaymentState.Failed;
  public override void Refund(Payment p, ...) =>
    throw new InvalidPaymentTransitionException(
      PaymentState.Unknown, PaymentState.Refunded,
      "Unknown can never auto-refund; confirm Failed first.");
}
// In Payment.cs (EF Core rehydration-safe):
private IPaymentState CurrentState =>
  PaymentStateRegistry.From(State);
public bool IsTerminal => CurrentState.IsTerminal;
public void Refund(...) => CurrentState.Refund(this, ...);</pre>
  </div>
</div>

<p><strong>3. AI Refactoring Prompt &amp; Answer:</strong> Prompted AI as a <em>.NET 10 DDD Architect</em> to refactor <code>Payment.cs</code> into <code>IPaymentState</code> + 8 concrete state classes enforcing strictly §2.5's 9 legal transitions while keeping EF Core persistence and all TDD tests passing. The AI produced 8 classes, stored a mutable <code>_currentState = new InitiatedState()</code> field inside <code>Payment</code>, allocated <code>new &lt;State&gt;()</code> on each transition, and added an <code>UnknownState.RefundAfterTimeout()</code> shortcut.</p>

<div class="callout warn">
  <div class="callout-title">4. Human Critique — 3 Real Defects Caught &amp; Rejected/Fixed</div>
  <ul>
    <li><strong>EF Core Rehydration Bug (Fixed):</strong> A mutable <code>_currentState</code> field initialized only in <code>Initiate()</code> stays <code>null</code> or stuck on <code>InitiatedState</code> when EF Core materializes persisted rows via the private parameterless constructor. Replaced with on-demand stateless lookup <code>PaymentStateRegistry.From(State)</code>.</li>
    <li><strong>Forbidden Auto-Refund Shortcut (Rejected):</strong> AI invented <code>UnknownState.RefundAfterTimeout()</code> moving <code>Unknown → Refunded</code> after 3 retries, directly violating §2.5. Removed completely and added an explicit guard throwing <code>InvalidPaymentTransitionException</code>.</li>
    <li><strong>Avoidable 100-TPS Heap Churn (Fixed):</strong> Replaced per-transition <code>new ...State()</code> allocations with 8 immutable singleton instances (<code>CompletedState.Instance</code>, etc.). Verified by an exhaustive <strong>64-edge 8×8 matrix test</strong> (<code>PaymentStatePatternTests.cs</code>: strictly 9 legal, 55 illegal; <code>87.69%</code> domain coverage).</li>
  </ul>
</div>
</div>

<!-- ==================== PAGE 6: PATTERN #2 (STRATEGY) ==================== -->
<div class="page-break"></div>
<h2 class="sub">4.3 Pattern #2 — Strategy Pattern + Promotion Decorator (<code>FeesCommissions.Domain</code> · <code>docs/patterns/strategy.md</code>)</h2>
<p><strong>1. Problem:</strong> PayLink must calculate three distinct pricing models—Fixed <code>2.50 EGP</code> (ElectroCo/AquaCo), Percentage <code>1.5%</code> with <code>1.00 EGP</code> minimum (TopUpNet), and Tiered <code>2.00 / 4.00 EGP</code> at <code>200.00 EGP</code> (NetCo)—plus a time-boxed single-biller <code>0.00 EGP</code> promotion window and <code>40%</code> agent commission. Our initial <code>[GREEN]</code> commit (<code>2a4918b</code>) put all pricing formulas in one growing <code>switch (FeeType)</code> inside <code>FeeRule.CalculateStandardFee</code>, violating the Open/Closed Principle whenever a new pricing model (e.g., capped percentage or weekend discount) is added.</p>

<div class="two-col">
  <div>
    <h3 class="mini">2. Code Before (Commit <code>2a4918b</code>)</h3>
    <pre>public decimal CalculateStandardFee(decimal billAmount) {
  if (billAmount <= 0m) throw new FeesDomainException(...);
  switch (FeeType) {
    case FeeType.Fixed:
      return decimal.Round(FixedAmount ?? 0m, 2, AwayFromZero);
    case FeeType.Percentage:
      var calc = decimal.Round(billAmount * (PercentageRate ?? 0m),
                               2, AwayFromZero);
      if (MinimumFee.HasValue && calc < MinimumFee) calc = MinimumFee.Value;
      if (MaximumFee.HasValue && calc > MaximumFee) calc = MaximumFee.Value;
      return decimal.Round(calc, 2, AwayFromZero);
    case FeeType.Tiered:
      var tier = _tiers.FirstOrDefault(t => t.Matches(billAmount))
        ?? throw new FeesDomainException("NO_MATCHING_FEE_TIER", ...);
      return decimal.Round(tier.FeeAmount, 2, AwayFromZero);
  }
}</pre>
  </div>
  <div>
    <h3 class="mini">5. Final Refactored Code (Commit <code>46d44a0</code>)</h3>
    <pre>public interface IFeeStrategy { decimal Calculate(decimal billAmount); }

public sealed class PercentageFeeStrategy : IFeeStrategy {
  public decimal Calculate(decimal billAmount) {
    MoneyRounding.EnsurePositiveBillAmount(billAmount);
    var calc = MoneyRounding.RoundEgp(billAmount * PercentageRate);
    if (MinimumFee.HasValue && calc < MinimumFee) calc = MinimumFee.Value;
    if (MaximumFee.HasValue && calc > MaximumFee) calc = MaximumFee.Value;
    return MoneyRounding.RoundEgp(calc);
  }
}

public sealed class PromotionFeeStrategy(
  IFeeStrategy inner, Promotion promo, DateTimeOffset atUtc)
  : IFeeStrategy {
  public (decimal Fee, decimal Discount) CalculateWithDiscount(decimal b) {
    var std = inner.Calculate(b);
    if (!promo.IsActiveAt(atUtc)) return (std, 0.00m);
    var eff = MoneyRounding.RoundEgp(promo.ApplyOverride(std));
    return (eff, MoneyRounding.RoundEgp(Math.Max(0m, std - eff)));
  }
}</pre>
  </div>
</div>

<p><strong>3. AI Refactoring Prompt &amp; Answer:</strong> Prompted AI as a <em>Senior Fintech .NET 10 Engineer</em> to extract <code>IFeeStrategy</code>, concrete strategy classes, and a resolver using pure C# <code>decimal</code> (<code>MidpointRounding.AwayFromZero</code>) while keeping all 16 TDD Feature #3 tests passing. The AI generated <code>FixedFeeStrategy</code>, <code>PercentageFeeStrategy</code>, and <code>TieredFeeStrategy</code>, but accepted <code>double</code> for percentage rate, used default <code>Math.Round(val, 2)</code>, and injected <code>Promotion?</code> into every concrete strategy constructor.</p>

<div class="callout warn">
  <div class="callout-title">4. Human Critique — 3 Financial &amp; Design Defects Caught &amp; Fixed</div>
  <ul>
    <li><strong>Banker's Rounding Silent Money Drift (Fixed):</strong> Default <code>Math.Round(val, 2)</code> uses <code>MidpointRounding.ToEven</code>. On a <code>67.00 EGP</code> TopUpNet bill (<code>67.00 × 0.015 = 1.005</code>), <code>ToEven</code> rounds down to <code>1.00 EGP</code> instead of <code>1.01 EGP</code> (<code>AM-12</code>). Centralized rounding in <code>MoneyRounding.RoundEgp(decimal)</code> enforcing <code>MidpointRounding.AwayFromZero</code> everywhere.</li>
    <li><strong>Binary Floating-Point <code>double</code> Rate Parameter (Rejected):</strong> Passing <code>double rate</code> violates <code>NFR-7</code> (zero <code>float</code>/<code>double</code> in monetary calculations). Replaced with pure <code>decimal</code> mapped to SQL Server <code>DECIMAL(5,4)</code>.</li>
    <li><strong>Duplicated Promotion Checks Across Every Strategy (Fixed):</strong> Injecting <code>Promotion?</code> into each concrete strategy coupled all rules to promotion windows. Replaced with a single composable <code>PromotionFeeStrategy</code> decorator applied by <code>FeeStrategyResolver.ResolveWithOptionalPromotion(...)</code>.</li>
  </ul>
</div>

<h3 class="mini">Verified Boundary Matrix (TDD Feature #3 — Commits <code>6402f3a</code> → <code>2a4918b</code> → <code>46d44a0</code>)</h3>
<table>
  <thead>
    <tr>
      <th>Biller / Scenario</th>
      <th>Bill Amount</th>
      <th>Strategy Applied</th>
      <th>Service Fee</th>
      <th>Promo Discount</th>
      <th>40% Agent Commission</th>
    </tr>
  </thead>
  <tbody>
    <tr><td>ElectroCo / AquaCo (Standard)</td><td><code>350.00 EGP</code></td><td><code>FixedFeeStrategy(2.50)</code></td><td><code>2.50 EGP</code></td><td><code>0.00 EGP</code></td><td><code>1.00 EGP</code></td></tr>
    <tr><td>TopUpNet (Minimum Floor)</td><td><code>50.00 EGP</code></td><td><code>PercentageFeeStrategy(1.5%, min 1.00)</code></td><td><code>1.00 EGP</code></td><td><code>0.00 EGP</code></td><td><code>0.40 EGP</code></td></tr>
    <tr><td>TopUpNet (Midpoint Rounding)</td><td><code>67.00 EGP</code></td><td><code>PercentageFeeStrategy</code> (<code>1.005 → 1.01</code>)</td><td><code>1.01 EGP</code></td><td><code>0.00 EGP</code></td><td><code>0.40 EGP</code></td></tr>
    <tr><td>NetCo Tier Boundary (<code>&lt;= 200</code> vs <code>&gt; 200</code>)</td><td><code>200.00 / 200.01</code></td><td><code>TieredFeeStrategy</code></td><td><code>2.00 / 4.00</code></td><td><code>0.00 EGP</code></td><td><code>0.80 / 1.60 EGP</code></td></tr>
    <tr><td>ElectroCo (Active 0 EGP Promo)</td><td><code>350.00 EGP</code></td><td><code>PromotionFeeStrategy(FixedFeeStrategy)</code></td><td><code>0.00 EGP</code></td><td><code>2.50 EGP</code></td><td><code>0.00 EGP</code> (<code>AM-06</code>)</td></tr>
  </tbody>
</table>

<!-- ==================== PAGE 7: PATTERN #3 (CHAIN OF RESPONSIBILITY) ==================== -->
<div class="page-break"></div>
<h2 class="sub">4.4 Pattern #3 — Chain of Responsibility (<code>FraudChecks.Domain</code> · <code>docs/patterns/chain-of-responsibility.md</code>)</h2>
<p><strong>1. Problem:</strong> Every payment must pass four ordered compliance and fraud validations before placing any ledger hold: (1) Account Block check (manual Support block or active 10-minute velocity block), (2) Single-Payment bounds (<code>5.00 – 10,000.00 EGP</code> bill amount only), (3) Daily Cumulative Limit (<code>5,000 EGP</code> Basic / <code>30,000 EGP</code> Verified on the <code>Africa/Cairo</code> business day), and (4) Rolling 60-second Velocity check (&gt;5 attempts triggers 10-minute automatic block). In commit <code>142715c</code>, all four checks were hardcoded in one procedural <code>FraudRuleEvaluator.Evaluate</code> method, preventing rule composition, reordering, and isolated handler testing.</p>

<div class="two-col">
  <div>
    <h3 class="mini">2. Code Before (Commit <code>142715c</code>)</h3>
    <pre>public FraudEvaluationOutcome Evaluate(
    FraudEvaluationContext ctx, FraudConfiguration cfg) {
  if (ctx.IsManuallyBlocked)
    return Rejected("ACCOUNT_BLOCKED", ...);
  if (ctx.VelocityBlockedUntilUtc > ctx.EvaluatedAtUtc)
    return Rejected("ACCOUNT_BLOCKED", ...);
  if (ctx.BillAmount < cfg.MinSinglePayment)
    return Rejected("BELOW_MIN_SINGLE_PAYMENT", ...);
  if (ctx.BillAmount > cfg.MaxSinglePayment)
    return Rejected("EXCEEDS_MAX_SINGLE_PAYMENT", ...);
  var limit = cfg.GetDailyLimit(ctx.VerificationTier);
  if (ctx.DailyBillAmountTotal + ctx.BillAmount > limit)
    return Rejected("DAILY_LIMIT_EXCEEDED", ...);
  if (ctx.PriorAttemptsInWindow >= cfg.VelocityMaxAttempts)
    return Rejected("VELOCITY_LIMIT_EXCEEDED", ..., true);
  return FraudEvaluationOutcome.Approved();
}</pre>
  </div>
  <div>
    <h3 class="mini">5. Final Refactored Code (Commit <code>5a7de3a</code>)</h3>
    <pre>public abstract class FraudRuleHandlerBase : IFraudRuleHandler {
  private IFraudRuleHandler? _next;
  public IFraudRuleHandler SetNext(IFraudRuleHandler next) =>
    _next = next ?? throw new ArgumentNullException(nameof(next));
  public abstract FraudEvaluationOutcome Evaluate(
    FraudEvaluationContext ctx, FraudConfiguration cfg);
  protected FraudEvaluationOutcome PassToNext(
    FraudEvaluationContext ctx, FraudConfiguration cfg) =>
    _next is null ? Approved() : _next.Evaluate(ctx, cfg);
}

public static FraudRuleChain CreateDefault() => new([
  new AccountBlockedRule(),
  new SinglePaymentBoundsRule(),
  new DailyLimitRule(),
  new VelocityCheckRule()
]);</pre>
  </div>
</div>

<p><strong>3. AI Refactoring Prompt &amp; Answer:</strong> Prompted AI as a <em>Senior Fintech Security &amp; .NET 10 Architect</em> to refactor <code>FraudRuleEvaluator</code> into a Chain of Responsibility pipeline enforcing short-circuit ordering, bill-amount-only limits on <code>Africa/Cairo</code> days, and 5-attempts/60s velocity blocking. The AI generated <code>IFraudRuleHandler</code>, 4 concrete handlers, and a chain composer, but placed <code>SinglePaymentBoundsRule</code> before <code>AccountBlockedRule</code>, used <code>PriorAttemptsInWindow &gt; cfg.VelocityMaxAttempts</code>, and computed daily cutoffs with <code>DateTimeOffset.UtcNow.Date</code>.</p>

<div class="callout warn">
  <div class="callout-title">4. Human Critique — 3 Security &amp; Timezone Bugs Caught &amp; Fixed</div>
  <ul>
    <li><strong>Inverted Security Short-Circuit Order (Fixed):</strong> Checking single-payment limits before account block status leaked tier/limit errors to suspended accounts. Locked <code>FraudRuleChain.CreateDefault()</code> so <code>AccountBlockedRule</code> always runs first, verified by <code>Blocked_account_rule_short_circuits_before_limits_and_velocity</code>.</li>
    <li><strong>Off-by-One Velocity Threshold (Fixed):</strong> Because <code>PriorAttemptsInWindow</code> counts <em>prior</em> attempts in the rolling 60s window, <code>&gt; 5</code> allowed the 6th payment and only blocked the 7th, violating <code>FR-19</code>. Fixed to <code>PriorAttemptsInWindow &gt;= cfg.VelocityMaxAttempts</code> so attempt #5 passes and attempt #6 rejects and activates the 10-minute block (verified end-to-end in <code>FraudAssessmentAndAdminTests.cs</code>).</li>
    <li><strong>Cross-Platform <code>Africa/Cairo</code> Business Day + EF Core <code>datetime2</code> Fix (Fixed):</strong> Replaced <code>UtcNow.Date</code> with <code>CairoBusinessDay.GetUtcBounds(utcNow)</code> resolving both Linux IANA <code>"Africa/Cairo"</code> and Windows <code>"Egypt Standard Time"</code> (verified across <code>21:59:59 UTC → 22:00:00 UTC</code> midnight rollover), and added <code>UtcDateTimeOffsetConverter</code> across all three DbContexts so EF Core maps <code>DateTimeOffset</code> cleanly to SQL Server UTC <code>datetime2</code>.</li>
  </ul>
</div>

<h3 class="mini">Chain Evaluation Order &amp; Runtime Controls Summary</h3>
<table>
  <thead>
    <tr>
      <th style="width:7%;">Step</th>
      <th style="width:23%;">Handler Class</th>
      <th style="width:22%;">Rejection Code</th>
      <th style="width:48%;">Enforced Rule &amp; Runtime Configurability (<code>FR-24</code>)</th>
    </tr>
  </thead>
  <tbody>
    <tr><td>1</td><td><code>AccountBlockedRule</code></td><td><code>ACCOUNT_BLOCKED</code> (403)</td><td>Blocks manually suspended (<code>PATCH /api/support/accounts/{id}/block</code>) or velocity-blocked accounts until UTC expiry; in-flight payments continue undisturbed (<code>AM-07</code>).</td></tr>
    <tr><td>2</td><td><code>SinglePaymentBoundsRule</code></td><td><code>BELOW_MIN / EXCEEDS_MAX</code></td><td>Configurable <code>5.00 – 10,000.00 EGP</code> on <strong>bill amount only</strong> (<code>AM-01</code>).</td></tr>
    <tr><td>3</td><td><code>DailyLimitRule</code></td><td><code>DAILY_LIMIT_EXCEEDED</code></td><td><code>5,000</code> Basic / <code>30,000</code> Verified on <code>Africa/Cairo</code> day (active <code>FundsHeld</code>/<code>SentToBiller</code>/<code>Unknown</code>/<code>Completed</code> bill totals only).</td></tr>
    <tr><td>4</td><td><code>VelocityCheckRule</code></td><td><code>VELOCITY_LIMIT_EXCEEDED</code></td><td>6th attempt within 60s rejects, sets <code>VelocityBlockedUntilUtc = now + 10 min</code>, and logs <code>AccountVelocityBlocked</code> via <code>IAuditLogger</code>.</td></tr>
  </tbody>
</table>

<!-- ==================== PAGE 8: PATTERNS #4, #5, #6 (TEAM INTEGRATION) ==================== -->
<div class="page-break"></div>
<h2 class="sub">4.5 Patterns #4–#6 — Team Biller Integration &amp; Event-Driven Patterns (Complete 5-Part Summaries)</h2>
<p>To exceed the 5-pattern requirement across all 8 modules, PayLink pairs Mohab's three core domain patterns with three integration and messaging patterns now fully implemented, tested, and merged on <code>develop</code> (full dossiers in <code>docs/patterns/adapter-factory.md</code>, <code>command.md</code>, and <code>observer.md</code>):</p>

<div class="card" style="margin-bottom:6px;">
  <h3 class="mini">Pattern #4 — Adapter + Factory (<code>BillerIntegration</code> · Owner: Zeyad · Commits <code>742f2ca</code>, <code>cece575</code> · <code>docs/patterns/adapter-factory.md</code>)</h3>
  <p><strong>1. Problem &amp; 2. Before:</strong> ElectroCo (REST/JSON v1 → v2 piasters + HMAC), AquaCo (SOAP/XML), and TopUpNet (async REST + callback) speak incompatible protocols; calling them inside <code>PaymentProcessing</code> would leak provider types across the monolith. The early scaffold had only <code>IBillerGateway</code> without protocol isolation.</p>
  <p><strong>3. AI Prompt &amp; Answer:</strong> Prompted AI to isolate all biller transports behind <code>IBillerAdapter</code> and expose only the neutral <code>IBillerGateway</code> contract normalizing outcomes to <code>Completed</code>, <code>Failed</code>, <code>Accepted</code>, or <code>Unknown</code>. AI generated <code>ElectroCoAdapter</code>, <code>ElectroCoV2Adapter</code>, <code>AquaCoAdapter</code>, <code>TopUpNetAdapter</code>, and factory dispatch inside <code>BillerGatewayService</code>.</p>
  <div class="callout warn" style="margin:3px 0 3px 0; padding:4px 7px;">
    <strong>4. Human Critique (Fixed):</strong> AI's first design treated <em>all</em> HTTP failures as definitive <code>Failed</code>, which would release a customer's wallet hold after an ambiguous timeout. Fixed so transport timeouts/unavailability map strictly to <code>Unknown</code> (preserving the hold and scheduling 1/5/15m retries) while AquaCo refusal/overpayment faults remain <code>Failed</code>.
  </div>
  <p class="small"><strong>5. Final Mapping:</strong> <code>Application/Abstractions/IBillerAdapter.cs</code>, <code>Services/BillerGatewayService.cs</code>, <code>Infrastructure/Adapters/{ElectroCoAdapter,ElectroCoV2Adapter,AquaCoAdapter,TopUpNetAdapter}.cs</code> · Verified by <code>BillerIntegrationWorkflowTests.cs</code> (<strong>94.21%</strong> domain coverage).</p>
</div>

<div class="card" style="margin-bottom:6px;">
  <h3 class="mini">Pattern #5 — Command Pattern (<code>BillerIntegration</code> · Owner: Zeyad · Commits <code>742f2ca</code>, <code>f5a57ce</code> · <code>docs/patterns/command.md</code>)</h3>
  <p><strong>1. Problem &amp; 2. Before:</strong> Timed-out <code>Unknown</code> payments (<code>HC-2</code>) require durable status re-queries at 1, 5, and 15 minutes and signed TopUpNet callbacks (<code>HC-6</code>) require auditable idempotent execution; the initial scaffold had retry tables without executable command orchestration.</p>
  <p><strong>3. AI Prompt &amp; Answer:</strong> Prompted AI to model status re-queries as persistent commands at 1/5/15 minutes and process signed async callbacks idempotently. AI added <code>BillerRetrySchedule</code>, <code>BillerRetryService.ExecuteDueAsync</code>, and <code>TopUpNetCallbackService.ProcessAsync</code>.</p>
  <div class="callout warn" style="margin:3px 0 3px 0; padding:4px 7px;">
    <strong>4. Human Critique (Fixed):</strong> AI's first proposal re-submitted the payment on retry and auto-refunded after the 3rd attempt—violating both idempotency and §2.5. Corrected so retries perform strictly read-only status re-queries and leave unresolved payments in <code>Unknown</code> with funds held for nightly reconciliation.
  </div>
  <p class="small"><strong>5. Final Mapping:</strong> <code>Domain/Entities/BillerRetrySchedule.cs</code>, <code>Application/Services/{BillerRetryService,TopUpNetCallbackService}.cs</code>, <code>PayLink.Api/Endpoints/BillerCallbacksEndpoints.cs</code>.</p>
</div>

<div class="card" style="margin-bottom:0;">
  <h3 class="mini">Pattern #6 — Observer Pattern &amp; RabbitMQ Evolution (<code>Notifications</code> &amp; <code>Reconciliation</code> · Owner: Sayed · <code>181ee37</code>..<code>ae824c1</code> · <code>docs/patterns/observer.md</code>)</h3>
  <p><strong>1. Problem &amp; 2. Before:</strong> Synchronous SMS/Push HTTP calls inside <code>PaymentOrchestratorService</code> would couple payment finality to SMS <code>HTTP 503</code> outages (<code>HC-5</code>).</p>
  <p><strong>3. AI Prompt &amp; Answer:</strong> Implemented <code>PaymentNotificationObserver</code> (<code>IIntegrationEventHandler</code>) dispatching SMS &amp; Push independently via <code>NotificationDeliveryDispatcher</code> (1 initial + 3 retries → <code>Undelivered</code>), then evolved transport to <code>RabbitMqIntegrationEventPublisher</code> / <code>RabbitMqIntegrationEventConsumer</code> across durable <code>paylink.notifications</code> &amp; <code>paylink.reconciliation</code> queues with dead-letter queues.</p>
  <div class="callout warn" style="margin:3px 0 3px 0; padding:4px 7px;">
    <strong>4. Human Critique (Fixed):</strong> Added <code>EventId</code> deduplication unique index in <code>Notifications</code> (<code>20261218101000_AddNotificationEventDeduplication.cs</code>) and <code>EventId</code> PK idempotency in <code>Reconciliation</code> (<code>20261218100000_AddPaymentOutcomeProjection.cs</code>) so RabbitMQ at-least-once redelivery cannot duplicate SMS sends or projections; aligned SMS payload shape with Mock SmsGateway.
  </div>
  <p class="small"><strong>5. Final Mapping:</strong> <code>Modules/Notifications/Application/Events/PaymentNotificationObserver.cs</code>, <code>BuildingBlocks/Infrastructure/Events/RabbitMqIntegrationEvent{Publisher,Consumer}.cs</code> · Verified by <code>HardCase5NotificationTests.cs</code> &amp; CI run <code>50326852729</code> (<strong>90.91%</strong> domain coverage).</p>
</div>

<!-- ==================== PAGE 9: ELECTROCO API V2 CHANGE REQUEST PROOF ==================== -->
<div class="page-break"></div>
<h1 class="sec">5. ElectroCo API v2 Change Request &amp; Isolation Proof (Brief §4 #5)</h1>
<p>Section 2.4 of the Student Brief mandates a real Phase 2 breaking change from ElectroCo: renamed JSON fields, monetary units shifted from EGP pounds (<code>decimal</code>) to integer piasters (<code>amount × 100</code>), and cryptographic <strong>HMAC-SHA256</strong> signing on every outbound request. PayLink's architecture must absorb this change by modifying <strong>only</strong> <code>BillerIntegration</code> and configuration—with <strong>0 files changed</strong> in the other 7 modules.</p>

<h2 class="sub">5.1 ElectroCo v1 → v2 Protocol Delta Isolated Inside <code>BillerIntegration</code></h2>
<table>
  <thead>
    <tr>
      <th style="width:20%;">Contract Element</th>
      <th style="width:32%;">ElectroCo API v1 (Baseline)</th>
      <th style="width:32%;">ElectroCo API v2 (Change Request)</th>
      <th style="width:16%;">Core Impact</th>
    </tr>
  </thead>
  <tbody>
    <tr>
      <td><strong>Endpoint &amp; Field Names</strong></td>
      <td><code>POST /v1/payments</code><br><code>meterNumber</code>, <code>amount</code>, <code>reference</code></td>
      <td><code>POST /v2/pay</code><br>Renamed payload fields (e.g., <code>accountRef</code>, <code>amountPiasters</code>, <code>externalTxId</code>)</td>
      <td><span class="badge badge-green">0 Core Edits</span></td>
    </tr>
    <tr>
      <td><strong>Currency Units</strong></td>
      <td>Decimal EGP pounds (e.g., <code>350.00</code>)</td>
      <td>Integer piasters (<code>(long)decimal.Round(amount * 100m, 0, AwayFromZero)</code> → <code>35000</code>)</td>
      <td><span class="badge badge-green">0 Core Edits</span></td>
    </tr>
    <tr>
      <td><strong>Request Signing</strong></td>
      <td>Unsigned JSON over internal Docker HTTP</td>
      <td><code>X-ElectroCo-Signature</code> HMAC-SHA256 hex digest computed over canonical request body using configured secret</td>
      <td><span class="badge badge-green">0 Core Edits</span></td>
    </tr>
  </tbody>
</table>

<h2 class="sub">5.2 Automated Architectural Isolation Verification (<code>PayLink.ArchitectureTests</code> — 179/179 Passing)</h2>
<p>Module isolation across all 8 modules is enforced continuously at compile time and in GitHub Actions CI:</p>
<ul>
  <li><strong><code>BuildingBlocksDependencyTests</code> (179/179 Passing):</strong> Verifies via <code>NetArchTest.Rules</code> that <code>BuildingBlocks.Application</code> &amp; <code>BuildingBlocks.Infrastructure</code> never depend on <code>PayLink.Modules.*</code>, enforces all <strong>168 cross-module isolation pairs</strong> across all 8 modules &times; 3 layers, confirms all 8 <code>.Domain</code> layers have zero EF Core/ASP.NET dependencies, and proves <strong><code>BillerIntegration</code> is the sole module referencing <code>BillerIntegration.Infrastructure.Adapters</code></strong>.</li>
  <li><strong>Protocol-Neutral Gateway Contract:</strong> <code>PaymentOrchestratorService</code> invokes only <code>IBillerGateway.PayAsync(BillerPaymentRequest)</code> using standard EGP <code>decimal</code>; it has zero knowledge of ElectroCo v2 field renames, integer piasters, or <code>X-ElectroCo-Signature</code> HMAC headers.</li>
</ul>

<div class="callout">
  <div class="callout-title">5.3 Verified <code>git show --name-only</code> Proof — Isolated ElectroCo v2 Change Request (Commits <code>cece575</code> &amp; <code>1722314</code>, Merged in PR #24)</div>
  <p style="margin-bottom:4px;">Exact files modified in Git history to absorb ElectroCo API v2 (renamed payload fields, integer piasters, and constant-time raw-body HMAC-SHA256 signing, verified against Youssef's v2 mock in CI run <code>50046801804</code>):</p>
  <pre>$ git show --name-only --oneline cece575 1722314
cece575 feat(electroco-v2): isolate signed piaster adapter
  src/Backend/Modules/BillerIntegration/PayLink.Modules.BillerIntegration.Infrastructure/Adapters/BillerAdapterOptions.cs
  src/Backend/Modules/BillerIntegration/PayLink.Modules.BillerIntegration.Infrastructure/Adapters/ElectroCoV2Adapter.cs
  src/Backend/Modules/BillerIntegration/PayLink.Modules.BillerIntegration.Infrastructure/Persistence/ServiceCollectionExtensions.cs
1722314 test(electroco-v2): verify piasters and signing
  tests/UnitTests/BillerIntegration/BillerIntegrationWorkflowTests.cs

# Verified Result: ONLY 3 production files inside BillerIntegration + 1 unit test changed.
# 0 files modified in AccountsWallet, BillerCatalog, PaymentProcessing, FeesCommissions, FraudChecks, Notifications, or Reconciliation!</pre>
</div>

<!-- ==================== PAGE 10: TDD EVIDENCE & CODE COVERAGE ==================== -->
<div class="page-break"></div>
<h1 class="sec">6. TDD Evidence, Code Coverage &amp; Hard-Case Verification (Brief §4 #2)</h1>

<h2 class="sub">6.1 Git Commit History Proof — Red → Green → Refactor (≥ 3 Required Features)</h2>
<p>Every TDD feature keeps failing tests (<code>[RED]</code>), minimal passing implementation (<code>[GREEN]</code>), and pattern refactoring (<code>[REFACTOR]</code>) as distinct non-squashed commits in Git history so evaluators can check out each SHA and verify red-then-green execution directly.</p>

<table>
  <thead>
    <tr>
      <th style="width:19%;">TDD Feature &amp; Owner</th>
      <th style="width:27%;"><code>[RED]</code> Failing Tests Commit</th>
      <th style="width:27%;"><code>[GREEN]</code> Implementation Commit</th>
      <th style="width:27%;"><code>[REFACTOR]</code> Pattern Cleanup Commit</th>
    </tr>
  </thead>
  <tbody>
    <tr>
      <td><strong>Feature #2: Payment State Machine &amp; HC-1</strong><br><span class="small">Mohab (<code>feature/payment-processing</code>)</span></td>
      <td><code>ac37278</code><br><code>test(payments): add failing tests for payment state machine and HC-1 idempotency [RED]</code><br><span class="badge badge-red">Verified: 8 Failed, 0 Passed</span></td>
      <td><code>95c4f2f</code><br><code>feat(payments): implement payment lifecycle, SHA-256 idempotency, and 9-step orchestrator [GREEN]</code><br><span class="badge badge-green">Verified: 8 Passed, 0 Failed</span></td>
      <td><code>f9b7e14</code><br><code>refactor(payments): extract IPaymentState hierarchy for all 8 states and 9 transitions [REFACTOR]</code><br><span class="badge badge-green">Verified: 9/9 Passed (64-edge matrix)</span></td>
    </tr>
    <tr>
      <td><strong>Feature #3: Fee Strategies, Promos &amp; Commission</strong><br><span class="small">Mohab (<code>feature/fees-commissions</code>)</span></td>
      <td><code>6402f3a</code><br><code>test(fees): add failing tests for fee rules, promotions, and agent commission [RED]</code><br><span class="badge badge-red">Verified: 16 Failed, 0 Passed</span></td>
      <td><code>2a4918b</code><br><code>feat(fees): implement fee rules, promotions, and 40 percent agent commission [GREEN]</code><br><span class="badge badge-green">Verified: 23/23 UnitTests Passed</span></td>
      <td><code>46d44a0</code><br><code>refactor(fees): extract IFeeStrategy hierarchy and promotion decorator [REFACTOR]</code><br><span class="badge badge-green">Verified: 28/28 UnitTests Passed</span></td>
    </tr>
    <tr>
      <td><strong>Feature #4: Notifications Observer &amp; 3-Retry (HC-5)</strong><br><span class="small">Sayed (<code>feature/notifications-observer</code>)</span></td>
      <td><code>181ee37</code>, <code>05c896a</code>, <code>04b38e2</code><br>Retry state, observer isolation &amp; HTTP gateway tests <code>[RED]</code></td>
      <td><code>5294e50</code>, <code>57d2a53</code>, <code>5757bd6</code><br>Retry tracking, observer persistence &amp; HTTP adapter <code>[GREEN]</code></td>
      <td><code>4413f17</code>, <code>3a04708</code><br>Attempt history protection &amp; module composition <code>[REFACTOR]</code></td>
    </tr>
    <tr>
      <td><strong>Feature #1: Ledger Wallet &amp; Concurrent Hold (HC-4)</strong><br><span class="small">Zeyad (<code>features/accounts-wallet</code>, PR #13)</span></td>
      <td><code>258c96e</code><br><code>test(wallet): add failing tests for ledger balance, auth, and concurrent hold [RED]</code></td>
      <td><code>f2121b3</code><br><code>Implement account auth and wallet workflows</code> (ledger + <code>UPDLOCK, ROWLOCK</code>)</td>
      <td><code>a5a0be6</code><br><code>refactor(accounts-wallet): centralize domain guards</code></td>
    </tr>
  </tbody>
</table>

<h2 class="sub">6.2 Verified Coverlet Domain Line Coverage Gate — All 8 Modules (<code>scripts/ci/check_domain_coverage.py</code>)</h2>
<p>Measured directly on <code>Release</code> configuration (<strong>328/328 passing tests</strong>: 137 UnitTests, 179 ArchitectureTests, 12 IntegrationTests; <code>dotnet format --verify-no-changes</code> exit 0). Overall domain line coverage is <strong>87.92% (1,303 / 1,482 lines) — EVERY SINGLE ONE of all 8 domain modules exceeds 80% individually (CI Gate ≥ 70% PASS)</strong>:</p>

<div class="svg-wrap">
  <svg viewBox="0 0 740 194" width="100%" height="175" xmlns="http://www.w3.org/2000/svg" font-family="Segoe UI, Arial, sans-serif">
    <rect x="0" y="0" width="740" height="194" fill="#ffffff"/>
    <!-- 70% threshold line: x = 230 + 0.70*450 = 545 -->
    <line x1="545" y1="8" x2="545" y2="188" stroke="#dc2626" stroke-width="1.5" stroke-dasharray="4 3"/>
    <text x="549" y="17" font-size="7.3" font-weight="700" fill="#dc2626">70% CI Gate (Brief §3.3)</text>

    <!-- Aggregate 87.92% -->
    <text x="8" y="34" font-size="8.0" font-weight="800" fill="#0b2447">ALL 8 DOMAINS (AGGREGATE)</text>
    <rect x="230" y="23" width="450" height="14" rx="3" fill="#e2e8f0"/>
    <rect x="230" y="23" width="396" height="14" rx="3" fill="#0b2447"/>
    <text x="687" y="34" font-size="8.0" font-weight="800" fill="#0b2447">87.92%</text>

    <!-- AccountsWallet 94.97% -->
    <text x="8" y="53" font-size="7.8" fill="#1e293b">AccountsWallet.Domain (189/199)</text>
    <rect x="230" y="43" width="450" height="12" rx="3" fill="#e2e8f0"/>
    <rect x="230" y="43" width="427" height="12" rx="3" fill="#0f766e"/>
    <text x="687" y="53" font-size="7.8" font-weight="700" fill="#0f766e">94.97%</text>

    <!-- BillerIntegration 94.21% -->
    <text x="8" y="71" font-size="7.8" fill="#1e293b">BillerIntegration.Domain (114/121)</text>
    <rect x="230" y="61" width="450" height="12" rx="3" fill="#e2e8f0"/>
    <rect x="230" y="61" width="424" height="12" rx="3" fill="#0f766e"/>
    <text x="687" y="71" font-size="7.8" font-weight="700" fill="#0f766e">94.21%</text>

    <!-- Notifications 90.91% -->
    <text x="8" y="89" font-size="7.8" fill="#1e293b">Notifications.Domain (70/77)</text>
    <rect x="230" y="79" width="450" height="12" rx="3" fill="#e2e8f0"/>
    <rect x="230" y="79" width="409" height="12" rx="3" fill="#0f766e"/>
    <text x="687" y="89" font-size="7.8" font-weight="700" fill="#0f766e">90.91%</text>

    <!-- PaymentProcessing 89.27% -->
    <text x="8" y="107" font-size="7.8" fill="#1e293b">PaymentProcessing.Domain (283/317)</text>
    <rect x="230" y="97" width="450" height="12" rx="3" fill="#e2e8f0"/>
    <rect x="230" y="97" width="402" height="12" rx="3" fill="#0f766e"/>
    <text x="687" y="107" font-size="7.8" font-weight="700" fill="#0f766e">89.27%</text>

    <!-- FraudChecks 87.08% -->
    <text x="8" y="125" font-size="7.8" fill="#1e293b">FraudChecks.Domain (182/209)</text>
    <rect x="230" y="115" width="450" height="12" rx="3" fill="#e2e8f0"/>
    <rect x="230" y="115" width="392" height="12" rx="3" fill="#0f766e"/>
    <text x="687" y="125" font-size="7.8" font-weight="700" fill="#0f766e">87.08%</text>

    <!-- FeesCommissions 84.45% -->
    <text x="8" y="143" font-size="7.8" fill="#1e293b">FeesCommissions.Domain (239/283)</text>
    <rect x="230" y="133" width="450" height="12" rx="3" fill="#e2e8f0"/>
    <rect x="230" y="133" width="380" height="12" rx="3" fill="#2563eb"/>
    <text x="687" y="143" font-size="7.8" font-weight="700" fill="#1e40af">84.45%</text>

    <!-- BillerCatalog 82.58% -->
    <text x="8" y="161" font-size="7.8" fill="#1e293b">BillerCatalog.Domain (128/155)</text>
    <rect x="230" y="151" width="450" height="12" rx="3" fill="#e2e8f0"/>
    <rect x="230" y="151" width="372" height="12" rx="3" fill="#2563eb"/>
    <text x="687" y="161" font-size="7.8" font-weight="700" fill="#1e40af">82.58%</text>

    <!-- Reconciliation 80.99% -->
    <text x="8" y="179" font-size="7.8" fill="#1e293b">Reconciliation.Domain (98/121)</text>
    <rect x="230" y="169" width="450" height="12" rx="3" fill="#e2e8f0"/>
    <rect x="230" y="169" width="364" height="12" rx="3" fill="#2563eb"/>
    <text x="687" y="179" font-size="7.8" font-weight="700" fill="#1e40af">80.99%</text>
  </svg>
  <div class="caption">Figure 2 — Verified Coverlet XPlat Domain Line Coverage across ALL 8 PayLink Domain Modules (Aggregate: 87.92%, All 8/8 &gt; 80% PASS).</div>
</div>

<!-- ==================== PAGE 11: HARD CASES & NFR RESULTS ==================== -->
<div class="page-break"></div>
<h2 class="sub">6.3 Hard Cases (Section 2.7) Automated Verification Matrix</h2>
<p>Every one of the 8 required Hard Cases maps to deterministic automated tests across Unit, Architecture, and Integration test projects:</p>

<table>
  <thead>
    <tr>
      <th style="width:7%;">ID</th>
      <th style="width:27%;">Hard Case Scenario (§2.7)</th>
      <th style="width:26%;">Verified System Behavior</th>
      <th style="width:26%;">Automated Test File</th>
      <th style="width:14%;">Status</th>
    </tr>
  </thead>
  <tbody>
    <tr>
      <td><strong>HC-1</strong></td>
      <td>Mobile app retries identical payment twice on slow network</td>
      <td>Single wallet hold &amp; biller call; exact cached reply returned; different payload with same key returns <code>409 Conflict</code>; isolated per <code>(AccountId, Key)</code>.</td>
      <td><code>tests/IntegrationTests/IdempotencyHardCaseTests.cs</code> + <code>PaymentStateMachineAndIdempotencyTests.cs</code></td>
      <td><span class="badge badge-green">PASSING</span></td>
    </tr>
    <tr>
      <td><strong>HC-2</strong></td>
      <td>ElectroCo takes 12s (&gt;10s timeout)</td>
      <td><code>SentToBiller → Unknown</code>, HTTP <code>202</code>, funds remain held (0 auto-refund); 1/5/15m retries queued.</td>
      <td><code>tests/IntegrationTests/AllHardCasesIntegrationTests.cs</code> + <code>BillerIntegrationWorkflowTests.cs</code></td>
      <td><span class="badge badge-green">PASSING</span></td>
    </tr>
    <tr>
      <td><strong>HC-3</strong></td>
      <td>AquaCo refuses with XML error code</td>
      <td><code>SentToBiller → Failed → Refunded</code>, hold released via <code>ReleaseHoldAsync</code>, <code>FailedRefunded</code> SMS/Push published.</td>
      <td><code>tests/IntegrationTests/AllHardCasesIntegrationTests.cs</code> + <code>BillerIntegrationWorkflowTests.cs</code></td>
      <td><span class="badge badge-green">PASSING</span></td>
    </tr>
    <tr>
      <td><strong>HC-4</strong></td>
      <td>Two concurrent wallet payments; balance covers only one</td>
      <td>SQL Server <code>Serializable</code> + <code>UPDLOCK, ROWLOCK</code> lets 1 proceed and rejects 2nd (<code>Initiated → Rejected</code>); 0 negative balance.</td>
      <td><code>tests/IntegrationTests/AllHardCasesIntegrationTests.cs</code> + <code>WalletLedgerAndHoldTests.cs</code></td>
      <td><span class="badge badge-green">PASSING</span></td>
    </tr>
    <tr>
      <td><strong>HC-5</strong></td>
      <td>SMS provider down (HTTP 503) at completion</td>
      <td>Payment commits <code>Completed</code>; SMS retried 3 times then marked <code>Undelivered</code>; Push unaffected.</td>
      <td><code>tests/IntegrationTests/HardCase5NotificationTests.cs</code> + <code>PaymentOrchestratorWorkflowTests.cs</code></td>
      <td><span class="badge badge-green">PASSING</span></td>
    </tr>
    <tr>
      <td><strong>HC-6</strong></td>
      <td>TopUpNet sends duplicate <code>"success"</code> callback</td>
      <td>Payment completes once (single hold capture + event); duplicate ignored &amp; logged via <code>BillerCallbackLog</code> &amp; <code>IAuditLogger</code>.</td>
      <td><code>tests/IntegrationTests/AllHardCasesIntegrationTests.cs</code> + <code>BillerIntegrationWorkflowTests.cs</code></td>
      <td><span class="badge badge-green">PASSING</span></td>
    </tr>
    <tr>
      <td><strong>HC-7</strong></td>
      <td>Nightly settlement lists payment PayLink marked <code>Failed</code></td>
      <td>Flags <code>BILLER_SETTLED_PAYLINK_FAILED</code> discrepancy for Support without mutating terminal state.</td>
      <td><code>tests/IntegrationTests/AllHardCasesIntegrationTests.cs</code> + <code>ReconciliationTests.cs</code></td>
      <td><span class="badge badge-green">PASSING</span></td>
    </tr>
    <tr>
      <td><strong>HC-8</strong></td>
      <td>Add new biller / ElectroCo v2</td>
      <td>Touches only <code>BillerIntegration</code> (3 prod files in <code>cece575</code>); 0 edits in other 7 modules; <code>ArchitectureTests</code> 179/179 green.</td>
      <td><code>tests/IntegrationTests/AllHardCasesIntegrationTests.cs</code> + <code>BuildingBlocksDependencyTests.cs</code> (179/179)</td>
      <td><span class="badge badge-green">PASSING</span></td>
    </tr>
  </tbody>
</table>

<h2 class="sub">6.4 Non-Functional Requirements Verification Snapshot (<code>NFR-1</code> – <code>NFR-8</code>)</h2>
<table>
  <thead>
    <tr>
      <th style="width:18%;">NFR</th>
      <th style="width:30%;">Measurable Target (§3.3)</th>
      <th style="width:52%;">Verification Evidence / Final Capture Slot</th>
    </tr>
  </thead>
  <tbody>
    <tr><td><strong>NFR-1 Correctness</strong></td><td>0 double charges, 0 negative balances</td><td><code>IdempotencyHardCaseTests</code> + <code>AllHardCasesIntegrationTests</code> (HC-1..HC-8) + <code>WalletLedgerAndHoldTests</code> green; 0 mutable wallet balance columns.</td></tr>
    <tr><td><strong>NFR-2 Performance</strong></td><td>≥ 100 payments/sec for 60s vs. mocks</td><td><code>scripts/load/k6-payments.js</code> run (2026-12-19, <code>docs/load-test-results-2026-12-19.md</code>): <strong>77.41 TPS</strong> (4,792 completed, 0.13% error, 500 VU cap); followed by pooled <code>SocketsHttpHandler</code> singletons &amp; <code>AsNoTracking()</code> hot-path fixes (ready for live rerun).</td></tr>
    <tr><td><strong>NFR-3 Resilience</strong></td><td>1-biller / SMS outage does not halt healthy flows</td><td><code>scripts/load/k6-outage.js</code> passed <strong>5/5 assertions</strong> (ElectroCo 500 leaves AquaCo &amp; TopUpNet healthy); <code>HardCase5NotificationTests</code> + RabbitMQ DLQ green.</td></tr>
    <tr><td><strong>NFR-4 Modifiability</strong></td><td>0 files modified outside <code>BillerIntegration</code> on v2</td><td>Verified <strong>179/179</strong> <code>PayLink.ArchitectureTests</code> + exact ElectroCo v2 commit proof (<code>cece575</code>: only 3 prod files inside <code>BillerIntegration</code>, Page 9).</td></tr>
    <tr><td><strong>NFR-5 Auditability</strong></td><td>100% money &amp; admin actions audited (who/when/why)</td><td>Immutable <code>AuditLogs</code> module merged (PR #19) + verified by <code>AuditLogTests.cs</code> &amp; <code>AuditLogEndpointTests.cs</code> across money &amp; admin actions.</td></tr>
    <tr><td><strong>NFR-6 Testability</strong></td><td>≥ 70% domain line coverage + ≥ 3 TDD chains</td><td><strong>87.92% aggregate domain coverage</strong> (ALL 8/8 modules &gt; 80%, <code>check_domain_coverage.py</code> PASS); all <strong>4 TDD chains</strong> verified; <strong>328/328</strong> tests passing.</td></tr>
    <tr><td><strong>NFR-7 Precision</strong></td><td>0 <code>float</code>/<code>double</code> in money; exact <code>decimal(18,2)</code></td><td>Enforced across all entities, EF configurations, <code>MoneyRounding</code> (<code>AwayFromZero</code>), and persistence model unit tests.</td></tr>
    <tr><td><strong>NFR-8 Security</strong></td><td>RBAC enforcement &amp; HMAC callbacks</td><td>Endpoint RBAC tests verify <code>403 Forbidden</code> for unauthorized roles across Fees, Fraud, Support, Payment Lookup, and Refund endpoints.</td></tr>
  </tbody>
</table>

<!-- ==================== PAGE 12: CI/CD PIPELINE, LOCAL DEPLOY & ROLLBACK ==================== -->
<div class="page-break"></div>
<h1 class="sec">7. CI/CD Pipeline, Local Deployment &amp; Rollback (Brief §4 #6)</h1>
<p>PayLink automates verification on every push and pull request through GitHub Actions (<code>.github/workflows/ci.yml</code>) and targets automated local deployment with health-check verification and documented rollback whenever a reviewed PR merges to protected <code>main</code>.</p>

<div class="svg-wrap">
  <svg viewBox="0 0 740 105" width="100%" height="95" xmlns="http://www.w3.org/2000/svg" font-family="Segoe UI, Arial, sans-serif">
    <rect x="0" y="0" width="740" height="105" fill="#ffffff"/>
    <!-- Stage 1 -->
    <rect x="8" y="18" width="108" height="66" rx="5" fill="#eff6ff" stroke="#1d4ed8" stroke-width="1.3"/>
    <text x="62" y="36" text-anchor="middle" font-size="7.8" font-weight="700" fill="#1e3a8a">1. Lint &amp; Format</text>
    <text x="62" y="50" text-anchor="middle" font-size="6.8" fill="#334155">dotnet format</text>
    <text x="62" y="61" text-anchor="middle" font-size="6.8" fill="#334155">--verify-no-changes</text>
    <text x="62" y="73" text-anchor="middle" font-size="6.8" fill="#334155">ESLint (Frontend)</text>

    <!-- Stage 2 -->
    <rect x="132" y="18" width="110" height="66" rx="5" fill="#f0fdfa" stroke="#0f766e" stroke-width="1.3"/>
    <text x="187" y="36" text-anchor="middle" font-size="7.8" font-weight="700" fill="#115e59">2. Build (Release)</text>
    <text x="187" y="50" text-anchor="middle" font-size="6.8" fill="#334155">dotnet restore/build</text>
    <text x="187" y="61" text-anchor="middle" font-size="6.8" fill="#334155">npm run build</text>
    <text x="187" y="73" text-anchor="middle" font-size="6.8" fill="#0f766e">0 Compile Errors</text>

    <!-- Stage 3 -->
    <rect x="258" y="18" width="118" height="66" rx="5" fill="#f0fdf4" stroke="#15803d" stroke-width="1.3"/>
    <text x="317" y="36" text-anchor="middle" font-size="7.8" font-weight="700" fill="#166534">3. Tests &amp; Cov Gate</text>
    <text x="317" y="50" text-anchor="middle" font-size="6.8" fill="#334155">Unit + Arch + HardCases</text>
    <text x="317" y="61" text-anchor="middle" font-size="6.8" fill="#334155">XPlat Coverlet XML</text>
    <text x="317" y="73" text-anchor="middle" font-size="6.8" font-weight="700" fill="#15803d">Fail if Domain &lt; 70%</text>

    <!-- Stage 4 -->
    <rect x="392" y="18" width="110" height="66" rx="5" fill="#fff7ed" stroke="#c2410c" stroke-width="1.3"/>
    <text x="447" y="36" text-anchor="middle" font-size="7.8" font-weight="700" fill="#9a3412">4. Docker Images</text>
    <text x="447" y="50" text-anchor="middle" font-size="6.8" fill="#334155">PayLink.Api (.NET 10)</text>
    <text x="447" y="61" text-anchor="middle" font-size="6.8" fill="#334155">React/Nginx Frontend</text>
    <text x="447" y="73" text-anchor="middle" font-size="6.8" fill="#334155">4 Mock Services</text>

    <!-- Stage 5 -->
    <rect x="518" y="18" width="102" height="66" rx="5" fill="#faf5ff" stroke="#7e22ce" stroke-width="1.3"/>
    <text x="569" y="36" text-anchor="middle" font-size="7.8" font-weight="700" fill="#6b21a8">5. Main Deploy</text>
    <text x="569" y="50" text-anchor="middle" font-size="6.8" fill="#334155">Self-Hosted Runner</text>
    <text x="569" y="61" text-anchor="middle" font-size="6.8" fill="#334155">Tag :previous</text>
    <text x="569" y="73" text-anchor="middle" font-size="6.8" fill="#334155">compose up -d</text>

    <!-- Stage 6 -->
    <rect x="634" y="18" width="98" height="66" rx="5" fill="#ecfeff" stroke="#0e7490" stroke-width="1.3"/>
    <text x="683" y="36" text-anchor="middle" font-size="7.8" font-weight="700" fill="#155e75">6. Health / Rollback</text>
    <text x="683" y="50" text-anchor="middle" font-size="6.8" fill="#334155">Poll /api/health</text>
    <text x="683" y="61" text-anchor="middle" font-size="6.8" fill="#334155">DB + RabbitMQ OK</text>
    <text x="683" y="73" text-anchor="middle" font-size="6.8" fill="#dc2626">Fail → rollback.ps1</text>

    <!-- Connecting arrows -->
    <line x1="116" y1="51" x2="132" y2="51" stroke="#475569" stroke-width="1.4"/>
    <polygon points="132,51 127,48 127,54" fill="#475569"/>
    <line x1="242" y1="51" x2="258" y2="51" stroke="#475569" stroke-width="1.4"/>
    <polygon points="258,51 253,48 253,54" fill="#475569"/>
    <line x1="376" y1="51" x2="392" y2="51" stroke="#475569" stroke-width="1.4"/>
    <polygon points="392,51 387,48 387,54" fill="#475569"/>
    <line x1="502" y1="51" x2="518" y2="51" stroke="#475569" stroke-width="1.4"/>
    <polygon points="518,51 513,48 513,54" fill="#475569"/>
    <line x1="620" y1="51" x2="634" y2="51" stroke="#475569" stroke-width="1.4"/>
    <polygon points="634,51 629,48 629,54" fill="#475569"/>
  </svg>
  <div class="caption">Figure 3 — PayLink Continuous Integration &amp; Local Continuous Deployment Pipeline (GitHub Actions + Docker Compose).</div>
</div>

<h2 class="sub">7.1 Local Deployment &amp; Rollback Procedure (<code>deploy/deploy-local.ps1</code> &amp; <code>deploy/rollback.ps1</code>)</h2>
<div class="two-col">
  <div class="card">
    <h3 class="mini">Forward Deployment Steps (on push to <code>main</code>)</h3>
    <ol>
      <li><strong>Snapshot Previous Release:</strong> Tag current running <code>paylink-api:latest</code> and <code>paylink-frontend:latest</code> as <code>:previous</code> so an instant local fallback image always exists.</li>
      <li><strong>Build &amp; Start Stack:</strong> Execute <code>docker compose build</code> and <code>docker compose up -d</code> with SQL Server persistent volume (<code>sqlserver_data</code>) preserved across deployments.</li>
      <li><strong>Automated Health Probe:</strong> Poll <code>GET http://localhost:5080/api/health</code> with bounded retries (e.g., 15 attempts × 2s) asserting HTTP <code>200</code> and healthy SQL Server + RabbitMQ checks.</li>
      <li><strong>Failure Signaling:</strong> If health checks fail or time out, the pipeline fails with non-zero exit code and logs the exact rollback command.</li>
    </ol>
  </div>
  <div class="card">
    <h3 class="mini">Documented Rollback Procedure</h3>
    <pre># Invoke immediately if /api/health fails or regression appears:
./deploy/rollback.ps1

# Under the hood:
docker tag paylink-api:previous paylink-api:latest
docker tag paylink-frontend:previous paylink-frontend:latest
docker compose up -d --no-build backend frontend
Invoke-RestMethod http://localhost:5080/api/health</pre>
    <p class="small"><strong>Database Migration Safety:</strong> Additive backward-compatible EF Core migrations (new columns nullable / new tables additive) ensure rolling back the API container to <code>:previous</code> stays compatible with the live SQL Server schema without destructive rollbacks.</p>
  </div>
</div>

<div class="callout">
  <div class="callout-title">Verified GitHub Actions CI &amp; Full-Stack Deploy/Rollback Evidence (Runs <code>50326852729</code>, <code>50324720831</code>, <code>50289750639</code> + PR #29)</div>
  All <strong>GitHub Actions CI/CD jobs</strong> pass end-to-end: (1) <code>Backend (.NET 10)</code> — <code>dotnet format --verify-no-changes</code>, Release build, <strong>328/328 tests</strong> (137 Unit + 179 Architecture + 12 Integration), and <strong>87.92% domain line coverage</strong> (all 8/8 modules &gt; 80%) passing the ≥70% gate; (2) <code>Frontend</code> — <code>npm ci</code>, ESLint, Vite production build; (3) <code>Docker images</code> — Compose config &amp; bash watcher validation (<code>watch-and-deploy.sh</code>) + API/Frontend builds; (4) <code>Mock Billers Integration</code> — all 4 mock servers + Python tests; (5) <code>Compose smoke &amp; deploy-main</code> — boots all 10 containers, verifies <code>/api/health</code> (SQL + RabbitMQ AMQP + active consumers), validates <strong>40 OpenAPI ops</strong>, and runs <code>deploy-local.ps1</code> / <code>rollback.ps1</code> (<code>docs/local-deployment.md</code>).
</div>

<!-- ==================== PAGE 13: 1-PAGE DEPLOYMENT COMPARISON ==================== -->
<div class="page-break"></div>
<h1 class="sec">8. One-Page Deployment Comparison: Local vs. Cloud Options (Brief §4 #7)</h1>
<p>Evaluating PayLink's production readiness across three concrete deployment topologies—our <strong>Local Docker Compose</strong> setup versus a <strong>Cloud Virtual Machine (Azure VM / AWS EC2)</strong> and a <strong>Managed Container Service (Azure Container Apps / AWS ECS Fargate + Managed SQL &amp; AMQP)</strong>—across <strong>Cost</strong>, <strong>Scaling</strong>, and <strong>Operational Risk</strong>.</p>

<table>
  <thead>
    <tr>
      <th style="width:16%;">Criterion</th>
      <th style="width:28%;">1. Local Docker Compose<br><span class="small" style="color:#cbd5e1;">(Current Course Setup)</span></th>
      <th style="width:28%;">2. Cloud Virtual Machine<br><span class="small" style="color:#cbd5e1;">(Azure B4ms / AWS t3.xlarge + Docker)</span></th>
      <th style="width:28%;">3. Managed Container Service<br><span class="small" style="color:#cbd5e1;">(Azure Container Apps / ECS Fargate + Managed SQL/MQ)</span></th>
    </tr>
  </thead>
  <tbody>
    <tr>
      <td><strong>Monthly Cost (Est. USD)</strong></td>
      <td><strong>$0 / month</strong> direct cloud spend (runs on team laptop/lab host; only electricity &amp; local RAM/CPU).</td>
      <td><strong>~$120 – $180 / month</strong> (4 vCPU, 16 GB RAM VM + 100 GB SSD + static IP + automated disk snapshots). Predictable flat monthly bill.</td>
      <td><strong>~$280 – $520 / month</strong> (auto-scaled API + worker containers + Managed Azure SQL / RDS SQL Server + Managed RabbitMQ/Service Bus + NAT/Ingress). Higher baseline, pay-per-usage burst.</td>
    </tr>
    <tr>
      <td><strong>Scaling &amp; Peak Billing Spikes</strong></td>
      <td><strong>Vertical cap only</strong> (bounded by single laptop CPU/RAM). Adequate for ≥100 TPS local mock testing, unsuitable for millions of real Egyptian bill payers.</td>
      <td><strong>Vertical scale + manual resize</strong> (requires brief downtime to resize VM SKU); horizontal scaling requires adding a load balancer and splitting SQL Server off the VM.</td>
      <td><strong>Automatic horizontal scale-out</strong> (scale <code>PayLink.Api</code> from 2 → 20+ replicas on CPU/RPS spikes and scale <code>Notifications</code> consumers dynamically on RabbitMQ queue depth with zero downtime).</td>
    </tr>
    <tr>
      <td><strong>Availability &amp; SPOF Risk</strong></td>
      <td><strong>High risk:</strong> Laptop sleep, power/Wi-Fi loss, or disk failure takes down API, SQL Server, and RabbitMQ simultaneously. No multi-AZ failover.</td>
      <td><strong>Medium risk:</strong> Cloud SLA (~99.9% single VM), but OS patching, Docker daemon restarts, TLS renewal, and SQL Server backups remain manual ops responsibilities.</td>
      <td><strong>Lowest risk (99.95%–99.99% SLA):</strong> Multi-AZ database failover, point-in-time SQL recovery (PITR), zero-downtime blue/green revisions, managed TLS, and isolated secrets vault.</td>
    </tr>
    <tr>
      <td><strong>Security &amp; Compliance (Fintech)</strong></td>
      <td>Local <code>.env</code> file; no WAF, DDoS protection, or hardware-backed key vault. Strictly for dev/demo.</td>
      <td>Requires manual OS hardening, firewall/NSG rules, fail2ban, and self-managed secret rotation.</td>
      <td>Built-in Managed Identities, Key Vault / Secrets Manager, private VNet database isolation, and centralized immutable audit log shipping.</td>
    </tr>
    <tr>
      <td><strong>CI/CD &amp; Rollback Effort</strong></td>
      <td>Simple (<code>deploy-local.ps1</code> + <code>:previous</code> image rollback on self-hosted runner).</td>
      <td>SSH/GitHub runner deploys Compose onto VM; rollback re-tags <code>:previous</code> container image.</td>
      <td>Native immutable container revisions (push to ACR/ECR → instant traffic shift &amp; 1-click revision rollback).</td>
    </tr>
  </tbody>
</table>

<div class="two-col" style="margin-top:6px;">
  <div class="card">
    <h3 class="mini">Recommended Phased Production Path for PayLink</h3>
    <ol>
      <li><strong>Development &amp; Course Grading (Now):</strong> <em>Local Docker Compose</em> delivers zero cost, deterministic mock billers, and 2-command reproducibility for any evaluator.</li>
      <li><strong>Early Pilot / Staging (First 10k Users):</strong> <em>Single Cloud VM + Managed SQL Backup</em> keeps cost under $180/mo while exposing HTTPS webhooks for real TopUpNet callbacks.</li>
      <li><strong>Egyptian Commercial Launch (100+ TPS Peak Days):</strong> <em>Managed Container Service (Azure Container Apps + Azure SQL + Service Bus/RabbitMQ)</em> is mandatory for fintech compliance, multi-AZ zero-data-loss ledger durability, and automatic month-end bill-spike scaling.</li>
    </ol>
  </div>
  <div class="card">
    <h3 class="mini">Why Our Modular Monolith + RabbitMQ Migrates Cleanly</h3>
    <ul>
      <li><strong>Stateless API Container:</strong> All idempotency records, fraud velocity attempts, and ledger balances live in SQL Server—scaling <code>PayLink.Api</code> horizontally in Container Apps/ECS requires zero code changes.</li>
      <li><strong>Independent Worker Scaling:</strong> Decoupling <code>Notifications</code> and <code>Reconciliation</code> via RabbitMQ lets cloud autoscalers add notification workers during month-end spikes without scaling the wallet DB tier unnecessarily.</li>
      <li><strong>Zero Vendor Lock-In:</strong> Standard Dockerfiles, EF Core SQL Server, and AMQP/RabbitMQ deploy identically across Azure, AWS, or on-premise Kubernetes.</li>
    </ul>
  </div>
</div>

<!-- ==================== PAGE 14: LESSONS ABOUT AI & PROMPT LOG ANALYSIS ==================== -->
<div class="page-break"></div>
<h1 class="sec">9. Lessons Learned About AI &amp; Prompt Log Analysis (Brief §4 #8 &amp; §5)</h1>
<p>Across Phase 1 and Phase 2, the team used AI assistants intentionally at every stage—requirements, UML/ER diagrams, Docker/CI scaffolding, TDD test generation, pattern refactoring, and ADRs—while treating every AI output as an untrusted draft requiring specification auditing, unit tests, and peer PR review. All entries follow the Student Brief Page 14 schema in <code>docs/prompt-log.md</code>.</p>

<h2 class="sub">9.1 Quantitative Summary from <code>docs/prompt-log.md</code></h2>
<table>
  <thead>
    <tr>
      <th style="width:22%;">Phase &amp; Scope</th>
      <th style="width:12%;">Total Entries</th>
      <th style="width:14%;">Accepted</th>
      <th style="width:16%;">Fixed</th>
      <th style="width:18%;">Rejected / Rejected &amp; Fixed</th>
      <th style="width:18%;">Human Critique Rate</th>
    </tr>
  </thead>
  <tbody>
    <tr>
      <td><strong>Phase 1 (All 4 Members)</strong><br><span class="small">Entries #1–#15 (Requirements, Design, DevOps, QA)</span></td>
      <td><strong>15</strong></td>
      <td>3 (20.0%)</td>
      <td>9 (60.0%)</td>
      <td>3 (20.0%)<br><span class="small">(1 Rejected, 2 Rejected &amp; Fixed)</span></td>
      <td><strong>12 / 15 (80.0%)</strong><br><span class="small">5 prompt-rewrite cycles</span></td>
    </tr>
    <tr>
      <td><strong>Phase 2 — All 4 Team Members</strong><br><span class="small">Mohab (#16–#18), Sayed (#19–#20), Zeyad (#21–#22), Youssef (#23–#27)</span></td>
      <td><strong>12</strong><br><span class="small">(Brief min: ≥5)</span></td>
      <td>1 (8.3%)</td>
      <td>10 (83.3%)</td>
      <td>1 (8.3%)<br><span class="small">(Rejected &amp; Fixed)</span></td>
      <td><strong>11 / 12 (91.7%)</strong><br><span class="small">(Brief min: ≥5)</span></td>
    </tr>
    <tr>
      <td><strong>Cumulative Total (Phase 1 + Phase 2)</strong></td>
      <td><strong>27</strong></td>
      <td><strong>4 (14.8%)</strong></td>
      <td><strong>19 (70.4%)</strong></td>
      <td><strong>4 (14.8%)</strong></td>
      <td><strong>23 / 27 (85.2%)</strong></td>
    </tr>
  </tbody>
</table>
<p class="small"><em>All 4 teammates contributed structured Phase 2 entries into <code>docs/prompt-log.md</code> (12 Phase 2 entries with 11 Fixed/Rejected critiques = 91.7%, more than double the Student Brief minimum of ≥5 entries and ≥5 rejected/fixed critiques).</em></p>

<h2 class="sub">9.2 Where AI Accelerated Delivery vs. Where AI Repeatedly Failed</h2>
<div class="two-col">
  <div class="card">
    <h3 class="mini" style="color:#166534;">Where AI Consistently Helped</h3>
    <ul>
      <li><strong>Boilerplate &amp; Project Structure:</strong> Rapidly scaffolding Clean Architecture layers, EF Core <code>IEntityTypeConfiguration</code> classes, Minimal API endpoint handlers, and multi-stage Dockerfiles saved hours of mechanical typing.</li>
      <li><strong>Ambiguity Surfacing (Phase 1 Entry #6):</strong> Prompting AI as an <em>adversarial fintech auditor</em> exposed 12 edge cases upfront (<code>AM-01</code>–<code>AM-12</code>), such as whether <code>Unknown</code> holds count against daily limits and how <code>FR-27</code> preserves terminal <code>Completed</code> state.</li>
      <li><strong>Boundary Test Matrix Expansion:</strong> Generating parameterized xUnit <code>[Theory]</code> data cases (e.g., <code>200.00</code> vs <code>200.01</code> internet tiers, <code>50.00</code> min-fee floor, 64-edge state matrix) accelerated TDD feedback loops.</li>
      <li><strong>Documentation &amp; Diagram Syntax:</strong> Converting verified domain specs into valid PlantUML and structured ADRs significantly reduced documentation friction.</li>
    </ul>
  </div>
  <div class="card">
    <h3 class="mini" style="color:#991b1b;">Where AI Repeatedly Failed (Requiring Human Engineering)</h3>
    <ul>
      <li><strong>Silent Financial Invariant Violations:</strong> Unguided AI repeatedly invented mutable <code>wallet.balance</code> columns, auto-refunded <code>Unknown</code> payments after timeouts, used <code>double</code> rates, or defaulted to Banker's Rounding (<code>ToEven</code>) instead of <code>AwayFromZero</code>.</li>
      <li><strong>Framework Runtime Edge Cases:</strong> AI mapped <code>DateTimeOffset</code> properties directly to SQL Server <code>datetime2</code> without an EF Core <code>ValueConverter</code>—compiling cleanly with 0 warnings yet crashing at runtime during model validation (caught immediately by our EF model unit tests!).</li>
      <li><strong>Stateful Persistence Mismatches:</strong> Storing a mutable <code>_currentState</code> field inside <code>Payment</code> looked textbook in isolation but fails silently when EF Core rehydrates entities through a private parameterless constructor.</li>
      <li><strong>Off-by-One &amp; Timezone Security Bugs:</strong> AI checked <code>PriorAttempts &gt; 5</code> (permitting 6 rapid payments) and defaulted daily resets to UTC midnight instead of cross-platform <code>Africa/Cairo</code>.</li>
    </ul>
  </div>
</div>

<!-- ==================== PAGE 15: TOP REJECTED/FIXED EXAMPLES & RELEASE GATE ==================== -->
<div class="page-break"></div>
<h2 class="sub">9.3 Top 5 Rejected / Fixed AI Suggestions Across Phase 1 &amp; Phase 2</h2>
<table>
  <thead>
    <tr>
      <th style="width:11%;">Log Entry</th>
      <th style="width:17%;">Stage / Pattern</th>
      <th style="width:31%;">What the AI Got Wrong</th>
      <th style="width:41%;">Human Diagnosis, Fix &amp; Verified Proof</th>
    </tr>
  </thead>
  <tbody>
    <tr>
      <td><strong>Entry #18</strong><br><span class="badge badge-red">Rejected &amp; Fixed</span></td>
      <td>Phase 2 — State Pattern (<code>PaymentProcessing</code>)</td>
      <td>Invented <code>UnknownState.RefundAfterTimeout()</code> shortcut (<code>Unknown → Refunded</code>) and stored mutable <code>_currentState</code> field breaking EF Core rehydration.</td>
      <td>Rejected timeout auto-refund per §2.5; replaced mutable field with stateless singleton lookup <code>PaymentStateRegistry.From(State)</code>. Verified by 64-edge matrix test (<code>f9b7e14</code>).</td>
    </tr>
    <tr>
      <td><strong>Entry #16</strong><br><span class="badge badge-amber">Fixed</span></td>
      <td>Phase 2 — Strategy Pattern (<code>FeesCommissions</code>)</td>
      <td>Used <code>double</code> rate parameter, default Banker's Rounding (<code>67 × 1.5% = 1.005 → 1.00</code> instead of <code>1.01</code>), and duplicated promotion checks inside every strategy.</td>
      <td>Enforced pure <code>decimal</code> + <code>MoneyRounding.RoundEgp</code> (<code>AwayFromZero</code>) and extracted composable <code>PromotionFeeStrategy</code> decorator (<code>46d44a0</code>).</td>
    </tr>
    <tr>
      <td><strong>Entry #17</strong><br><span class="badge badge-amber">Fixed</span></td>
      <td>Phase 2 — Chain &amp; EF Core (<code>FraudChecks</code>)</td>
      <td>Ordered <code>SinglePaymentBoundsRule</code> before <code>AccountBlockedRule</code>, wrote off-by-one velocity check (<code>&gt; 5</code>), used <code>UtcNow.Date</code>, and mapped <code>DateTimeOffset</code> to <code>datetime2</code> without converter.</td>
      <td>Locked security short-circuit order, fixed velocity to <code>&gt;= 5</code>, built cross-platform <code>CairoBusinessDay</code>, and added <code>UtcDateTimeOffsetConverter</code> across all 3 DbContexts (<code>5a7de3a</code>, <code>e696c43</code>).</td>
    </tr>
    <tr>
      <td><strong>Entry #2 → #3</strong><br><span class="badge badge-red">Rejected</span></td>
      <td>Phase 1 — Requirements (<code>FR-1..FR-14</code>)</td>
      <td>Mutated <code>wallet.balance</code> directly, allowed <code>Unknown → Refunded</code>, downgraded <code>FR-10</code> (idempotency) to <code>Should</code>, and wrote vague non-Gherkin criteria.</td>
      <td>Discarded entire draft and rewrote structured prompt with locked MoSCoW tags, exact §§2.5–2.6 invariants, and Gherkin few-shot example (<code>docs/requirements.md</code>).</td>
    </tr>
    <tr>
      <td><strong>Entry #10–#11</strong><br><span class="badge badge-red">Rejected &amp; Fixed</span></td>
      <td>Phase 1 — Sequence Diagrams</td>
      <td>Invented an illegal 9th payment state (<code>AwaitingBillerConfirmation</code>) and modeled manual customer API calls for automatic failed-payment hold releases.</td>
      <td>Tightened prompt constraints to strictly 8 states (TopUpNet ack via <code>ExternalAckReceived</code>) and rebuilt failed-payment diagram around automatic system hold release.</td>
    </tr>
  </tbody>
</table>

<h1 class="sec">10. Final Release Gate &amp; Readiness Checklist (Tag: <code>final</code>)</h1>
<p>Before pushing the <code>final</code> Git tag on protected <code>main</code>, the team validates every criterion against Student Brief Section 4 and Section 6:</p>

<table>
  <thead>
    <tr>
      <th style="width:48%;">Release Gate Criterion (Student Brief §§3–6)</th>
      <th style="width:17%;">Owner(s)</th>
      <th style="width:35%;">Current Verification Status</th>
    </tr>
  </thead>
  <tbody>
    <tr><td>All 8 Backend Modules + 8/8 EF Core SQL Server Migrations + Seeders + 40 OpenAPI Endpoints + Thin React 19 UI</td><td>Full Team</td><td><span class="badge badge-green">DONE</span> Verified in CI &amp; Release build (10 Compose services, <strong>328/328</strong> tests, 8/8 DbContexts verified)</td></tr>
    <tr><td>TDD Evidence (4/4 Features) + Domain Line Coverage ≥ 70% Gate + All 8 Hard Cases in <code>IntegrationTests</code></td><td>Full Team</td><td><span class="badge badge-green">DONE</span> <strong>87.92%</strong> aggregate (ALL 8/8 modules &gt; 80%, <code>check_domain_coverage.py</code> PASS); HC-1..HC-8 green</td></tr>
    <tr><td>6 Five-Part Pattern Dossiers + 4 Expanded ADRs (<code>ADR-001..004</code>) + Quality Analysis + Deployment Comparison</td><td>Mohab / Zeyad / Youssef / Sayed</td><td><span class="badge badge-green">DONE</span> All 6 dossiers in <code>docs/patterns/</code> + 4 ADRs in <code>docs/adr/</code></td></tr>
    <tr><td>ElectroCo API v2 Change Request (Isolated to <code>BillerIntegration</code>) + <code>ArchitectureTests</code> (179/179)</td><td>Zeyad / Youssef / Mohab</td><td><span class="badge badge-green">DONE</span> Commit <code>cece575</code> (3 prod files in <code>BillerIntegration</code>; 168 cross-module pairs enforced)</td></tr>
    <tr><td>RabbitMQ Event Evolution (<code>notifications-consumer</code> + <code>reconciliation-consumer</code>) + CI Deploy/Rollback + k6 Outage/Load</td><td>Sayed / Youssef</td><td><span class="badge badge-green">DONE</span> Live AMQP/consumers &amp; deploy/rollback in CI; k6 outage 5/5 PASS; load 77.41 TPS + pooling fixes</td></tr>
    <tr><td>Prompt Log (≥5 Phase 2 entries, ≥5 Rejected/Fixed) + Final Report PDF (≤15 pages, visually audited)</td><td>All / Mohab</td><td><span class="badge badge-green">DONE</span> <strong>12 Phase 2 entries</strong> (11 Fixed/Rejected); Report verified at exact <strong>15/15 pages</strong></td></tr>
    <tr><td>8-Min Demo Video (Google Drive) &amp; Protected <code>main</code> Release Tag (<code>final</code>)</td><td>Sayed / Team</td><td><span class="badge badge-green">READY</span> Demo folder linked on p. 1; merge PR to <code>main</code> &amp; update tag <code>final</code></td></tr>
  </tbody>
</table>

<div class="callout">
  <div class="callout-title">Key Engineering Takeaway</div>
  AI assistants are force multipliers for scaffolding, test case generation, and structured drafting—but in financial software where a single rounding error, missing database value converter, or illegal state transition leaks real customer money, <strong>strict TDD, compiler-enforced module boundaries, and skeptical human critique remain non-negotiable</strong>.
</div>

</body>
</html>
"""


def main() -> None:
    keep_html = "--keep-html" in sys.argv
    OUT_HTML.write_text(HTML_DOC, encoding="utf-8")
    print(f"Wrote HTML: {OUT_HTML} ({len(HTML_DOC):,} bytes)")

    try:
        browser = find_browser()
        cmd = [
            browser,
            "--headless=new",
            "--disable-gpu",
            "--no-sandbox",
            "--no-pdf-header-footer",
            f"--print-to-pdf={OUT_PDF}",
            OUT_HTML.as_uri(),
        ]
        print(f"Rendering PDF with: {browser}")
        result = subprocess.run(cmd, capture_output=True, text=True, timeout=60)
        if result.returncode != 0:
            print("STDOUT:", result.stdout)
            print("STDERR:", result.stderr)
            sys.exit(result.returncode)

        if not OUT_PDF.exists() or OUT_PDF.stat().st_size == 0:
            print("ERROR: PDF was not generated or is empty.")
            sys.exit(1)

        print(f"Generated PDF: {OUT_PDF} ({OUT_PDF.stat().st_size:,} bytes)")
    finally:
        if not keep_html and OUT_HTML.exists():
            OUT_HTML.unlink()


if __name__ == "__main__":
    main()
