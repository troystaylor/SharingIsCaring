---
name: salesforce-hygiene-check
description: Audit open Salesforce opportunities for past-due close dates and opportunities with no logged activity in 14+ days, scoped to what was asked: a full hygiene check, just the overdue opportunities, or just the stale ones, with a suggested fix for each. Use to check pipeline data quality or plan CRM cleanup before a forecast review, without changing records.
---

# Salesforce Hygiene Check

## When to use this skill

- Checking pipeline data quality or planning CRM cleanup before a forecast review.

## How to do it

1. Call `discover` for Opportunity close-date and activity-recency operations.
2. Call `dispatch_readonly` to pull open opportunities with past-due close dates and no logged activity in 14+ days.
3. Scope to what was asked: full check, just overdue, or just stale.
4. Suggest a fix for each flagged opportunity; never change records directly.

## What to watch for

- Object: Opportunity.
- Read-only. This skill never changes records, even when it finds issues.
