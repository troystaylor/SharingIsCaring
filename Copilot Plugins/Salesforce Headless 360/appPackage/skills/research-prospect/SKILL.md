---
name: research-prospect
description: Build a prospect brief from web research and Salesforce, covering company facts, recent signals, likely priorities, contacts and ICP fit. Use to research a net-new company or person before outreach. Existing accounts: account-context.
---

# Research Prospect

## When to use this skill

- Researching a net-new company or person before outreach.
- For an existing account already in Salesforce, use account-context instead.

## How to do it

1. Confirm the company/person is not already an Account/Contact via a quick `dispatch_readonly` existence check.
2. Research web sources for company facts and recent signals.
3. Combine with any related Salesforce signals (for example existing contacts at the same company) if found.
4. Present a brief: company facts, recent signals, likely priorities, contacts, and ICP fit.

## What to watch for

- Read-only.
- If the company turns out to already be in Salesforce, redirect to account-context.
