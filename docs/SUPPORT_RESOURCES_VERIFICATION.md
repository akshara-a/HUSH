# Support Resources Verification Checklist

The configurable helpline catalogue lives at:
`backend/src/Hush.Infrastructure/Support/support-resources.json`

Before deploying HUSH publicly, verify every number, toll-free line, SMS keyword, website URL, and operating hour against the official government or organization source.

## Pre-Seeded India Resources
- **Tele-MANAS**: `14416` / Toll-free `1-800-891-4416` — `https://telemanas.mohfw.gov.in/` (Government of India 24/7 tele-mental health service)
- **Emergency Services (India)**: `112` (24/7 national emergency number)
- **Kiran Mental Health Helpline**: `1800-599-0019` *(explicitly flagged to re-verify active availability before deployment)*

## Additional Pre-Seeded Regions
- United States (`988`, `911`)
- United Kingdom (`116 123` Samaritans, `111` NHS Mental Health, `999`)
- Canada (`988`, `911`)
- Australia (`13 11 14` Lifeline, `000`)
- Global fallback (`https://findahelpline.com/`, local emergency services)

## Adding a New Country
Add a new entry to `countries[]` in `support-resources.json` and restart the API. No code changes are required.
