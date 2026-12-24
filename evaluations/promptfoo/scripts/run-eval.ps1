# Runs the local HUSH Promptfoo moderation evaluation against Ollama + Gemma
param(
    [switch]$SkipSync,
    [string]$FilterPattern = ""
)

$ErrorActionPreference = "Stop"
$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$evalRoot = Resolve-Path (Join-Path $scriptDir "..")
Set-Location $evalRoot

if (-not $SkipSync) {
    Write-Host "Syncing synthetic dataset to Promptfoo YAML..." -ForegroundColor Cyan
    node scripts/sync-dataset.mjs
}

Write-Host "Checking Ollama availability at http://localhost:11434..." -ForegroundColor Cyan
try {
    $tags = Invoke-RestMethod -Uri "http://localhost:11434/api/tags" -TimeoutSec 5
    Write-Host "Ollama is reachable. Installed models:" -ForegroundColor Green
    $tags.models | ForEach-Object { Write-Host "  - $($_.name)" }
} catch {
    Write-Error "Ollama is not reachable at http://localhost:11434. Start Ollama ('ollama serve') and ensure gemma4:e4b is pulled."
    exit 1
}

# Resolve promptfoo JS entrypoint directly to avoid Windows cmd.exe pipe parsing issues
$binRel = (Get-Content "node_modules\promptfoo\package.json" | ConvertFrom-Json).bin.promptfoo
$promptfooEntry = Join-Path "node_modules\promptfoo" $binRel

$evalArgs = @($promptfooEntry, "eval", "-c", "promptfooconfig.yaml", "--output", "reports/latest-results.json", "--no-progress-bar")
if (-not [string]::IsNullOrWhiteSpace($FilterPattern)) {
    Write-Host "Running Promptfoo evaluation (filtered: $FilterPattern)..." -ForegroundColor Cyan
    $evalArgs += @("--filter-pattern", $FilterPattern)
} else {
    Write-Host "Running full Promptfoo evaluation (60 cases x 2 prompts = 120 runs)..." -ForegroundColor Cyan
}

node @evalArgs

Write-Host "Sanitizing machine paths from raw Promptfoo output..." -ForegroundColor Cyan
node scripts/sanitize-report.mjs reports/latest-results.json

Write-Host "Generating HUSH evaluation metrics and HTML report..." -ForegroundColor Cyan
node scripts/generate-report.mjs reports/latest-results.json reports/hush-evaluation-report.html

Write-Host "Done! Reports saved in evaluations/promptfoo/reports/" -ForegroundColor Green
