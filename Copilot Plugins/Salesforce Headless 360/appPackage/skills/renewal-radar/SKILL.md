---
name: renewal-radar
description: Answer renewal questions from Salesforce opportunities and relevant evidence: scan the requested renewal window, compare at-risk renewals, or look up a current renewal date. Scope reads and blocks to the prompt; for account health or QBR preparation, use customer-health.
---

# Renewal Radar

## When to use this skill

- Scanning a renewal window, comparing at-risk renewals, or looking up one renewal date.
- For broader account health or QBR prep, use customer-health.

## How to do it

1. Call `discover` for Opportunity renewal-date and renewal-risk operations.
2. Call `dispatch_readonly` scoped to the requested renewal window or account.
3. Present the scan, comparison, or single lookup exactly as asked; don't widen scope unprompted.

## What to watch for

- Object: Opportunity (renewal).
- Read-only. Keep reads scoped tightly to the prompt.
