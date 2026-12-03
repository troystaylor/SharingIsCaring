---
name: pipeline-review
description: Answer questions about one rep's current pipeline, scoped to what was asked: a full review (stage spread and stalled deals), how much is at risk, which deals are stalled, or the biggest lever, from Salesforce stage aggregates, deal samples and closed-deal history. For changes over time, use deal-signals.
---

# Pipeline Review

## When to use this skill

- Asked for one rep's current pipeline: stage spread, stalled deals, how much is at risk, or the biggest lever.
- For changes over time/signals instead of a point-in-time view, use deal-signals.

## How to do it

1. Call `discover` for Opportunity stage-aggregate and closed-deal-history operations.
2. Call `dispatch_readonly` to pull stage aggregates, deal samples, and closed-deal history for the rep.
3. Scope to what was asked: full review, risk amount, stalled deals, or the single biggest lever.

## What to watch for

- Object: Opportunity.
- Read-only.
