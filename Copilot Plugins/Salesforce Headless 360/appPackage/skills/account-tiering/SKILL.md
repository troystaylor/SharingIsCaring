---
name: account-tiering
description: Rank an account list or full book into action tiers from Salesforce ICP fit, engagement, activity, contact, and opportunity data. Use to score accounts, prioritize coverage, decide where to focus, or identify accounts to activate, qualify, or deprioritize.
---

# Account Tiering

## When to use this skill

- Asked to rank, score, or tier a list of accounts (or a full book) by priority.
- Deciding where to focus, which accounts to activate or qualify, or which to deprioritize.

## How to do it

1. Call `discover` for operations returning Account fit/ICP data, engagement signals, activity history, Contact counts, and open Opportunity data.
2. Call `describe` to confirm which fields represent ICP fit and engagement.
3. Call `dispatch_readonly` across the requested account list (or full book) to pull fit, engagement, activity, contact, and opportunity data.
4. Compute tiers from the gathered signals and present a ranked table with the reasoning for each tier.

## What to watch for

- Objects: Account, Opportunity, Contact.
- Read-only. Produces a ranking, doesn't change records.
- Scope to the requested list; don't tier the whole org unless asked.
