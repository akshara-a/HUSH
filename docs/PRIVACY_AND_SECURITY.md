# Privacy & Security Model

## Core Commitments
- **No accounts or identity fields**: No usernames, emails, passwords, or public profiles.
- **No external LLM transmission**: Letters are sent exclusively to the local Ollama endpoint (`http://localhost:11434`).
- **No raw letter text in logs**: Serilog logs only structured metadata (`LetterId`, `Outcome`, `Severity`, `PiiRedacted`, `SupportType`, `ModerationOk`, `LatencyMs`). Request bodies are never logged.
- **PII detection & redaction**: `RegexPiiDetector` scans submitted text locally before storage. Detected spans are replaced (`[email removed]`, `[phone removed]`, `[id removed]`, etc.) and any letter with detected PII is held off the public wall.
- **Immediate purge on rejection**: Rejected letters clear `Title` and `Content` immediately before saving to PostgreSQL.
- **Automatic expiry**:
  - Published letters: **48 hours** from publication, then permanently deleted along with reactions, moderation rows, and linked safety events.
  - Held / rejected metadata: **24 hours**, never retained indefinitely.
- **Fail-closed AI Guardian**: If Ollama is offline, times out, returns empty output, invalid JSON, or unexpected categories, the letter is **never published** (it is held safely).
- **Prompt injection defense**: Submitted letters are wrapped in `<UNTRUSTED_USER_LETTER>...</UNTRUSTED_USER_LETTER>` with closing-tag escaping, explicit untrusted-data instructions, structured JSON format enforcement, strict server-side schema parsing, and deterministic post-checks.
- **Authenticated anonymous deletion**: `POST /api/letters` returns a random 256-bit `deletionToken` once. Only its SHA-256 hash is stored. `DELETE /api/letters/{id}` checks `X-Deletion-Token` via `CryptographicOperations.FixedTimeEquals`.
- **Security headers**: `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy: no-referrer`, restrictive `Permissions-Policy`.

## Honest Anonymity Disclosure

Submitting anonymously does not guarantee absolute anonymity across the internet. Reverse proxies, hosting platforms, CDNs, or network providers may temporarily process technical metadata (such as IP addresses, timestamps, or TLS fingerprints). HUSH itself avoids storing user identities and hashes remote addresses only transiently in memory for rate limiting.

## Operational Recommendations Before Production
1. Serve behind HTTPS with HSTS and strict reverse-proxy log redaction.
2. Bind Ollama strictly to `127.0.0.1` or an isolated private Docker network — never expose port `11434` publicly.
3. Replace default PostgreSQL credentials with environment-injected secrets (`ConnectionStrings__DefaultConnection`).
4. Run periodic database vacuuming/backups aligned with the 48-hour retention promise (avoid retaining long-lived backups of active letter tables).
5. Verify all helpline numbers in `backend/src/Hush.Infrastructure/Support/support-resources.json` before launch.
