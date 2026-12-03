---
name: team-pipeline
description: Answer questions about a manager’s team pipeline, scoped to what was asked: rep attainment, stage distribution, or opportunities needing attention and coaching. Use for a team pipeline review or pipeline meeting. One rep: pipeline-review.
---

# Team Pipeline

## When to use this skill

- Reviewing a manager's team pipeline or running a pipeline meeting.
- For one rep instead of the team, use pipeline-review.

## How to do it

1. Call `discover` for Opportunity operations scoped to the manager's team.
2. Call `dispatch_readonly` to pull rep attainment, stage distribution, and flagged opportunities across the team.
3. Scope to what was asked: attainment, stage distribution, or coaching opportunities.

## What to watch for

- Object: Opportunity.
- Read-only.
