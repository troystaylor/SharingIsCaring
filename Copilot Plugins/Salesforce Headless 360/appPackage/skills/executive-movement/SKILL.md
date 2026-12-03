---
name: executive-movement
description: Answer executive-change questions scoped to what was asked: a sweep of your accounts, one account, or one executive. Confirms moves against dated external sources, ties them to Salesforce contacts, accounts and open deals, and recommends the follow-up. Use to catch leadership changes, assess relationship risk or growth when a known contact moves, or prepare outreach. Separates confirmed changes from unverified signals and never writes to the CRM.
---

# Executive Movement

## When to use this skill

- Asked to check leadership changes across your accounts, one account, or one executive.
- Assessing relationship risk or growth when a known contact moves roles.

## How to do it

1. Call `discover` for Contact records tied to the accounts/executives in scope.
2. Call `dispatch_readonly` to pull the current Contact records and related open deals.
3. Check external, dated sources for executive moves and confirm matches against the Salesforce contacts before reporting.
4. Separate confirmed changes from unverified signals and recommend follow-up.

## What to watch for

- Objects: Contact, Account, Opportunity.
- Read-only. Never writes to the CRM, even when a move is confirmed.
- Always cite the dated external source for a confirmed move.
