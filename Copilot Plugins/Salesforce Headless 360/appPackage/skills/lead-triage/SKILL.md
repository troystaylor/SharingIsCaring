---
name: lead-triage
description: Answer who to focus on among your open leads and prospects, from Salesforce Lead, Account and activity data, research and email engagement, scoped to what was asked: a ranked worklist, who needs a reply today, one lead's priority and owner, or the best next action. Use when qualifying new leads, assessing ICP fit and intent, choosing an owner or deciding the response speed and next step.
---

# Lead Triage

## When to use this skill

- Qualifying new leads, assessing ICP fit and intent, or deciding response speed, owner, or next action.

## How to do it

1. Call `discover` for Lead, Account, and activity operations plus research and email-engagement signals.
2. Call `dispatch_readonly` to pull the open leads/prospects in scope.
3. Rank by fit and intent and scope the answer: full worklist, who needs a reply today, one lead's priority, or the best next action.

## What to watch for

- Objects: Lead, Account.
- Read-only. Recommends ownership/next action, doesn't reassign; pair with assign-target-to-sdr if reassignment is confirmed.
