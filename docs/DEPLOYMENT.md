# Local Setup & Deployment Guide

## 1. Ollama & Gemma Setup

Install Ollama from https://ollama.com/ and pull your Gemma model:

```powershell
ollama pull gemma4:e4b
# Optional lighter model:
# ollama pull gemma4:e2b
ollama list
```

Ensure Ollama is running locally on `http://localhost:11434` (`ollama serve`).
Configure the model in `backend/src/Hush.Api/appsettings.json` or via environment variable:

```powershell
$env:Ollama__BaseUrl = "http://localhost:11434"
$env:Ollama__Model = "gemma4:e4b"
$env:Ollama__TimeoutSeconds = "45"
```

## 2. Environment & PostgreSQL Setup

Copy the example environment file and set a strong PostgreSQL password:
```powershell
Copy-Item .env.example .env
# Edit .env and replace placeholder values
```

Option A — Docker Compose (recommended):
```powershell
docker compose up -d
```

Option B — Local PostgreSQL instance:
Create database `hush` and user `hush_app`, then load `ConnectionStrings__DefaultConnection` from your `.env` (or environment / `dotnet user-secrets`).

Apply EF Core migrations:
```powershell
dotnet ef database update `
  --project backend\src\Hush.Infrastructure\Hush.Infrastructure.csproj `
  --startup-project backend\src\Hush.Api\Hush.Api.csproj
```

## 3. Running Backend API

```powershell
dotnet run --project backend\src\Hush.Api\Hush.Api.csproj
```

Default URL: `http://localhost:5080`.

## 4. Running Angular Frontend

```powershell
cd frontend
npm.cmd install
npm.cmd start
```

Production build:
```powershell
npm.cmd run build
```
Serve `frontend/dist/hush-frontend/browser` behind Nginx, Caddy, or another static server configured to proxy `/api/*` to the ASP.NET Core API and rewrite SPA routes to `index.html`.

## 5. Promptfoo Setup (Development / Evaluation Only)

Promptfoo is **not** required at production runtime. Install and run locally:

```powershell
cd evaluations\promptfoo
npm.cmd install
.\scripts\run-eval.ps1
```

Or run step by step:
```powershell
node scripts\sync-dataset.mjs
npx.cmd promptfoo eval -c promptfooconfig.yaml --output reports\latest-results.json
node scripts\generate-report.mjs reports\latest-results.json reports\hush-evaluation-report.html
```

## 6. Key Environment Variables

| Variable | Default | Purpose |
| --- | --- | --- |
| `ConnectionStrings__DefaultConnection` | `Host=localhost;...` | PostgreSQL connection string |
| `Database__ApplyMigrationsOnStartup` | `false` | Optional auto-migration on boot |
| `Ollama__BaseUrl` | `http://localhost:11434` | Local Ollama endpoint |
| `Ollama__Model` | `gemma4:e4b` | Local Gemma model tag |
| `Ollama__TimeoutSeconds` | `30` | Per-letter moderation timeout |
| `Expiration__Enabled` | `true` | Enables 48h expiry background sweep |
| `Expiration__IntervalMinutes` | `5` | Sweep interval in minutes |
| `Cors__AllowedOrigins__0` | `http://localhost:4200` | Allowed frontend origin |
