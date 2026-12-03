---
name: forecast-narrative
description: Answer questions about a rep's or team's forecast, scoped to what was asked: a full walk-through (worst / commit / best case against quota, how the number builds, the deals driving it), where commit stands against quota, what's in the commit, or what changed, from Salesforce opportunity aggregates, top-deal samples and field history. For a broader pipeline and coaching view, use team-pipeline.
---

# Forecast Narrative

## When to use this skill

- Asked for a rep's or team's forecast walk-through, where commit stands vs. quota, what's in the commit, or what changed.
- For a broader pipeline and coaching view across a team, use team-pipeline instead.

## How to do it

1. Call `discover` for Opportunity aggregate and field-history operations.
2. Call `dispatch_readonly` to pull opportunity aggregates, a sample of top deals, and field history.
3. Scope to what was asked: full walk-through, commit-vs-quota, commit contents, or recent changes.

## What to watch for

- Object: Opportunity.
- Read-only.
- Use worst/commit/best framing only if the org actually tracks those categories.
