---
name: deal-advance-gap
description: Diagnose why one Salesforce opportunity is not advancing, scoped to what was asked: a broad stage-exit review, a specific blocker or gap, or a direct status question, using grounded Opportunity data and available email, documents, and Slack/Teams.
---

# Deal Advance Gap

## When to use this skill

- Asked why one opportunity isn't advancing, or for a broad stage-exit review across deals.

## How to do it

1. Call `discover` for Opportunity stage-history and stage-exit-criteria operations.
2. Call `dispatch_readonly` to pull the opportunity's current stage, history, and related activity.
3. Cross-reference available email, documents, or Slack/Teams for blockers.
4. Scope the answer: a broad review, one specific blocker, or a direct status answer.

## What to watch for

- Object: Opportunity.
- Read-only.
- For a scorecard-style qualification review instead, use deal-review.
