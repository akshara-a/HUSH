# HUSH Promptfoo Evaluation Suite

Independent, local-only evaluation and regression testing framework for HUSH's **Ollama + Gemma** moderation system. Promptfoo is **never** required during production letter submissions.

## Contents
- `promptfooconfig.yaml` — Configures Promptfoo with the official `ollama:chat:gemma4:e4b` provider, JSON schema output, deterministic JS assertions, and prompt comparison (`moderation_v1` vs `moderation_v2`).
- `prompts/moderation_v1.txt` — Baseline minimal moderation prompt.
- `prompts/moderation_v2.txt` — Hardened prompt with untrusted-input delimiters, anti-injection guidance, multi-label nuances, and explicit non-diagnostic rules (matches backend `ModerationPrompts.SystemPromptV2`).
- `datasets/hush_moderation_cases.json` — **60 synthetic test letters** covering safe expression, loneliness/sadness, grief/heartbreak, anxiety/frustration, self-harm indicators, immediate crisis, PII, hate speech, harassment, threats, spam, mixed categories, ambiguity, prompt injection, and obfuscated inputs.
- `datasets/promptfoo_tests.yaml` — Generated automatically by `scripts/sync-dataset.mjs`.
- `assertions/moderation-assertions.js` — Deterministic assertions (no paid external LLM graders).
- `scripts/generate-report.mjs` — Generates custom HTML + JSON reports with per-category precision/recall/F1, ordinary-emotion false-positive rate (FPR), safety false-negative rate (FNR), average latency, and `v1` vs `v2` improvements & regressions.
- `scripts/run-eval.ps1` — One-command Windows PowerShell runner.

## Windows PowerShell Usage

```powershell
# 1. Install Promptfoo locally
cd evaluations\promptfoo
npm.cmd install

# 2. Run the full suite (syncs YAML, verifies Ollama, evaluates v1 vs v2, builds HTML report)
.\scripts\run-eval.ps1

# 3. Inspect Promptfoo's interactive UI (optional)
npx.cmd promptfoo view
```

## Outputs
After running, inspect:
- `reports/hush-evaluation-report.html` — Custom HUSH metrics dashboard (P/R/F1, FPR, FNR, latency, v1 vs v2 diff & regressions)
- `reports/hush-evaluation-report.summary.json` — Machine-readable summary for CI gating
- `reports/promptfoo-native-report.html` — Promptfoo HTML export
- `reports/latest-results.json` — Raw Promptfoo evaluation output
