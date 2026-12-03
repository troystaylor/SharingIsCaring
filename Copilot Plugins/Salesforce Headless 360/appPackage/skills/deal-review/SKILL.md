---
name: deal-review
description: Review one deal and judge whether it is real, scoped to what was asked: a full review with a qualification scorecard read, e.g. MEDDIC (or the flags and recent activity when the org has no scorecard), the deal's risks alone, what happened lately, or what to do next, from Salesforce fields, contacts and activity plus email, documents and Slack/Teams. For stage-exit gaps and a sequenced path, use deal-advance-gap.
---

# Deal Review

## When to use this skill

- Asked to review one deal's qualification, risks, recent activity, or next actions.
- For stage-exit gaps and a sequenced path specifically, use deal-advance-gap instead.

## How to do it

1. Call `discover` for Opportunity fields, contact roles, and activity history.
2. Call `dispatch_readonly` to pull the opportunity's fields, contacts, and activity.
3. If the org has a qualification scorecard (for example MEDDIC fields), read it; otherwise fall back to flags and recent activity.
4. Scope to what was asked: full review, risks only, recent activity, or next actions.

## What to watch for

- Objects: Opportunity, Contact, Task.
- Read-only.
- Don't assume scorecard fields exist; check first and degrade gracefully.
