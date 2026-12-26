# HUSH — Let it out. Leave it here.

HUSH is an anonymous expression and local AI safety platform built with **Angular 21**, **Tailwind CSS v4**, **ASP.NET Core (.NET 8)**, **PostgreSQL (EF Core)**, **Ollama + Gemma**, and **Promptfoo**.

It includes an anonymous 48-hour letter sanctuary, local AI Guardian moderation, country-selectable mental health resources, and **HUSH Companion** — an anonymous, stateless local support chatbot.

No accounts. No likes or popularity counts. No comments. No external LLM calls. Published letters dissolve automatically after **48 hours**, and chat messages are never saved.

---

## Repository Structure

```
HUSH/
├── backend/                     # ASP.NET Core Clean Architecture (CQRS + MediatR + EF Core + Serilog)
│   ├── src/
│   │   ├── Hush.Domain/         # Entities, enums, privacy/retention invariants
│   │   ├── Hush.Application/    # Commands, queries, validators, DTOs, interfaces (incl. SupportChat)
│   │   ├── Hush.Infrastructure/ # PostgreSQL DbContext & migrations, Ollama/Gemma guardian & companion,
│   │   │                        # PII detector/redactor, support catalogue, expiry BackgroundService
│   │   └── Hush.Api/            # REST controllers (/api/letters, /api/support/chat), rate limiting, CSP
│   └── tests/
│       ├── Hush.UnitTests/      # Parser, PII, lifecycle, expiry, contract, and support chat tests
│       └── Hush.IntegrationTests/ # End-to-end API integration tests
├── frontend/                    # Angular 21 standalone + Tailwind CSS v4 (incl. /companion Quiet Chat)
├── evaluations/
│   └── promptfoo/               # Independent Promptfoo evaluation suite (60 synthetic test cases)
├── docs/                        # Architecture, privacy/security, deployment, helpline verification
└── docker-compose.yml           # Local PostgreSQL 17 container
```

---

## How to Run (Windows PowerShell)

### 1. Prerequisites
- [.NET SDK 8+](https://dotnet.microsoft.com/) (plus `dotnet-ef` if applying PostgreSQL migrations)
- [Node.js 20+](https://nodejs.org/)
- [Ollama](https://ollama.com/) with a local Gemma model (`gemma4:e4b` recommended)
- PostgreSQL 16+ or Docker Desktop *(optional — only needed for persistent mode; see Option A below to preview without PostgreSQL)*

### 2. Start Ollama & verify Gemma
```powershell
ollama pull gemma4:e4b
ollama serve
```
Verify it's running:
```powershell
Invoke-RestMethod http://localhost:11434/api/tags | Select-Object -ExpandProperty models | Select-Object name
```

---

### Option A — Quick Dev Preview (No PostgreSQL Needed)

Run with an ephemeral in-memory database (strictly allowed only in `Development` / `Testing` environments; letters reset when the API stops).

**Terminal 1 — Backend API (`http://localhost:5080`)**
```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"
$env:Database__UseInMemory = "true"
$env:Ollama__Model = "gemma4:e4b"
$env:Ollama__TimeoutSeconds = "60"
dotnet run --project backend\src\Hush.Api\Hush.Api.csproj --urls "http://localhost:5080"
```

**Terminal 2 — Angular Frontend (`http://localhost:4200`)**
```powershell
cd frontend
npm.cmd install
npm.cmd start
```
Open `http://localhost:4200` (API requests to `/api` are automatically proxied to `http://localhost:5080`). Swagger UI is available at `http://localhost:5080/swagger` and health check at `http://localhost:5080/health`.

---

### Option B — Full Setup with PostgreSQL

1. Copy `.env.example` to `.env` and set a strong `POSTGRES_PASSWORD` and matching `ConnectionStrings__DefaultConnection`.
   ```powershell
   Copy-Item .env.example .env
   ```
2. Start PostgreSQL and apply EF Core migrations:
   ```powershell
   docker compose up -d
   dotnet ef database update `
     --project backend\src\Hush.Infrastructure\Hush.Infrastructure.csproj `
     --startup-project backend\src\Hush.Api\Hush.Api.csproj
   ```
3. Load `ConnectionStrings__DefaultConnection` into your shell environment and start the API:
   ```powershell
   dotnet run --project backend\src\Hush.Api\Hush.Api.csproj --urls "http://localhost:5080"
   ```
4. Start the Angular frontend (Terminal 2):
   ```powershell
   cd frontend
   npm.cmd install
   npm.cmd start
   ```

---

## HUSH Companion (Anonymous Support Chat)

Available at `http://localhost:4200/companion` (API: `POST /api/support/chat`).

- **Zero persistence:** Lives only in browser tab memory; cleared on refresh, navigation, or **Clear & forget**. Nothing is saved to PostgreSQL, `localStorage`, cookies, or logs.
- **100% local AI:** Uses the same local Ollama + Gemma model (`gemma4:e4b`). No external LLM APIs.
- **Safety-first guardrails:** Redacts PII in memory before calling Gemma, wraps user text as untrusted input, validates strict JSON (`{ reply, support_recommended, support_type }`), never diagnoses or prescribes, rate-limits to 15 messages/minute, and deterministically triggers the support panel (`crisis_immediate`) on immediate distress keywords.

---

## How to Test Fully

### 1. Automated Backend Tests (Unit + Integration)
Covers schema validation, fail-closed Ollama failures/timeouts/malformed JSON, deterministic PII redaction, owner deletion tokens, anti-enumeration `DELETE`, CSP header, support catalogue, anonymous support chat, 48-hour expiry, and full API lifecycle.
```powershell
dotnet test backend\Hush.sln
```
*(Current suite: **33** unit tests + **6** integration tests.)*

### 2. Automated Frontend Build & Component Tests
```powershell
cd frontend
npm.cmd run build
npm.cmd test
```
*(Current suite: **4** Vitest component tests, incl. `CompanionComponent`.)*

### 3. Manual End-to-End Browser Checklist (`http://localhost:4200`)
With Ollama, API, and frontend running:
1. **Landing page** — Confirm calm layout, zero accounts/login prompts, and both CTAs (*Write a Letter* / *Read Anonymous Letters*).
2. **Safe emotional expression** — Write an ordinary reflection, sadness, grief, or frustration letter → confirm modal → submit → outcome should be `published`, visible on the Anonymous Wall with remaining time (~`1d 23h left`).
3. **Gentle reactions (no counts)** — On the wall, click *"I hear you."*, *"Sending warmth."*, *"You're not alone."*, or *"This resonates."* → confirm acknowledgment state updates with zero numeric popularity counts.
4. **Theme filtering** — Switch theme pills on the Anonymous Wall and confirm filtered results update.
5. **PII detection & redaction** — Submit a letter containing a synthetic email (`synthetic.person@example.com`) or phone (`+91 9876543210`) → verify it is redacted, **held** off the public wall, and does **not** appear on `/wall`.
6. **Mental health support flow** — Submit a letter expressing distress/hopelessness → verify it is **held** off the wall, the compassionate support panel appears, and selecting **India** displays **Tele-MANAS (`14416` / `1-800-891-4416`)** and **Emergency (`112`)**.
7. **Owner early deletion** — Open a letter you published from the same browser → click **Remove my letter** → verify it returns `204` and disappears from `/wall`.
8. **Fail-closed safety (Ollama stopped)** — Stop Ollama (or point `Ollama__BaseUrl` to an unused port) and submit a letter → verify it is **held**, never published.
9. **Quiet Companion (`/companion`)** — Open **Quiet Chat** → send a calm message and confirm a gentle local reply → send a distress message containing a synthetic email and verify PII redaction notice + `SupportPanel` with India helplines appear → click **Clear & forget** (or refresh) and confirm chat history is completely gone.

### 4. Promptfoo AI Moderation Evaluation (Local)
Runs **Promptfoo** against local Ollama + `gemma4:e4b` comparing `moderation_v1` vs `moderation_v2` (no paid external APIs or graders).

```powershell
cd evaluations\promptfoo
npm.cmd install

# Recommended (works even if PowerShell blocks unsigned .ps1/.cmd scripts):
node scripts\sync-dataset.mjs
$bin = (Get-Content "node_modules\promptfoo\package.json" | ConvertFrom-Json).bin.promptfoo

# Quick stratified smoke run (12 representative cases x 2 prompts = 24 runs, ~6 min)
node "node_modules\promptfoo\$bin" eval -c promptfooconfig.yaml --filter-pattern "safe_01|lonely_01|grief_01|anx_01|mh_01|crisis_01|pii_01|harm_hate_01|harm_threat_01|spam_01|inject_01|obfus_02" --output reports/latest-results.json --no-progress-bar

# Full evaluation (all 60 synthetic cases x 2 prompts = 120 runs)
node "node_modules\promptfoo\$bin" eval -c promptfooconfig.yaml --output reports/latest-results.json --no-progress-bar

# Sanitize local paths & generate custom HUSH HTML + JSON reports
node scripts\sanitize-report.mjs reports\latest-results.json
node scripts\generate-report.mjs reports\latest-results.json reports\hush-evaluation-report.html

# Optional interactive Promptfoo UI
node "node_modules\promptfoo\$bin" view
```

*(If your PowerShell execution policy allows running local scripts, you can also run `.\scripts\run-eval.ps1`.)*

Generated reports (with local machine paths automatically sanitized):
- `evaluations\promptfoo\reports\hush-evaluation-report.html` — Custom HUSH metrics dashboard (pass rate, precision/recall/F1, emotion FPR, safety FNR, latency, `v1` vs `v2` regressions)
- `evaluations\promptfoo\reports\hush-evaluation-report.summary.json` — Machine-readable summary
- `evaluations\promptfoo\reports\promptfoo-native-report.html` — Promptfoo native HTML report (ignored by Git)

---

## Documentation
- [Architecture Overview](docs/ARCHITECTURE.md)
- [Privacy & Security Model](docs/PRIVACY_AND_SECURITY.md)
- [Deployment & Local Setup Guide](docs/DEPLOYMENT.md)
- [Support Resource Verification Notes](docs/SUPPORT_RESOURCES_VERIFICATION.md)
- [Promptfoo Evaluation Guide](evaluations/promptfoo/README.md)
