---
name: customer-voice
description: Compile attributable customer quotes and themes from call transcripts and email threads across Salesforce-scoped accounts. Use to understand feedback on a feature, objection, competitor, or emerging issue, compare accounts, or surface recurring themes.
---

# Customer Voice

## When to use this skill

- Asked to understand feedback on a feature, objection, competitor, or emerging issue across customers.
- Comparing accounts or surfacing recurring themes from calls and email.

## How to do it

1. Call `discover` for Account-scoped call-transcript and email operations.
2. Call `dispatch_readonly` to pull transcripts and email threads across the relevant Salesforce-scoped accounts.
3. Extract attributable quotes and recurring themes, keeping each quote tied to its source account/contact.

## What to watch for

- Objects: Account, Contact (for scoping).
- Read-only.
- Always attribute quotes; don't present them anonymized.
