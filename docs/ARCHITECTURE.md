# HUSH Architecture

## Overview

HUSH separates user experience, moderation orchestration, persistence, and AI evaluation into clean boundaries so that **no letter can be published without passing local safety checks**, and **no paid/cloud LLM provider is ever used**.

```mermaid
flowchart LR
    U[User Browser] --> FE[Angular 21 + Tailwind CSS]
    FE -->|/api/letters, /api/support| API[ASP.NET Core Web API]
    API --> MED[MediatR + FluentValidation]
    MED --> PII[RegexPiiDetector]
    MED --> AI[OllamaModerationService]
    AI -->|Localhost HTTP /api/chat| OLLAMA[Ollama + Gemma 4]
    MED --> DB[(PostgreSQL via EF Core)]
    BG[LetterExpirationBackgroundService] -->|Every 5 min| DB
    PF[Promptfoo Dev/CI Suite] -.->|Independent eval| OLLAMA
```

## Backend Clean Architecture (`backend/src`)

1. **`Hush.Domain`**
   - Entities: `Letter`, `Reaction`, `ModerationResult`, `SafetyEvent`.
   - Domain transitions: `Publish()` (+48h expiry), `Hold()` (+24h retention), `RejectAndPurgeContent()` (clears `Title` & `Content` immediately, +24h metadata retention).
2. **`Hush.Application`**
   - CQRS via **MediatR** + **FluentValidation** pipeline behavior.
   - Commands: `SubmitLetterCommand`, `AddReactionCommand`, `DeleteLetterCommand`.
   - Queries: `GetPublishedLettersQuery`, `GetPublishedLetterByIdQuery`.
   - Enforces deterministic safety invariants even after Gemma responds (fail-closed on failure, PII always held, harmful/spam never published, `mental_health_support` always enables support).
3. **`Hush.Infrastructure`**
   - `HushDbContext` + `HushDbContextFactory` + Npgsql migrations (`Persistence/Migrations`).
   - `OllamaModerationService` + `ModerationResponseParser` (strict JSON schema validation + delimiter escaping).
   - `RegexPiiDetector` (local email, phone incl. India +91, SSN, Aadhaar-format, Luhn card, URL, social handle, IP, street address redaction).
   - `OwnerTokenService` (cryptographic random deletion token hashed with SHA-256 and verified in constant time).
   - `SupportResourceCatalogue` (configurable JSON catalogue for India, US, UK, Canada, Australia, Global).
   - `LetterExpirationBackgroundService` (`PeriodicTimer`, deletes expired letters, reactions, moderation results, and safety events).
4. **`Hush.Api`**
   - Public endpoints:
     - `POST /api/letters`
     - `GET /api/letters`
     - `GET /api/letters/{id}`
     - `POST /api/letters/{id}/reactions`
     - `DELETE /api/letters/{id}` (requires `X-Deletion-Token` header)
     - `GET /api/support/countries`
     - `GET /api/support/resources?country=IN`
     - `GET /health`
   - No internal moderation endpoints are exposed publicly.
   - Fixed-window rate limiting per ephemeral SHA-256 IP bucket (never persisted/logged).

## Why Reactions Have No Counts

HUSH intentionally avoids likes, follower counts, comment threads, or leaderboards. `GET /api/letters` returns only distinct reaction keys (`i_hear_you`, `sending_warmth`, `you_are_not_alone`, `this_resonates`) so readers know someone quietly acknowledged the letter without creating a popularity contest.

## Mental Health Support Separation

`support_recommended` and `support_type` (`none`, `emotional`, `mental_health`, `crisis_immediate`) are evaluated independently of `publish_decision` (`publish`, `hold`, `reject`). Ordinary grief or sadness can be published with gentle emotional support, while possible self-harm or immediate danger is held off the public wall and paired with a compassionate support panel and country-specific helplines.
