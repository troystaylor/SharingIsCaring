---
name: success-plan-review
description: Review Success Plans in Gainsight CS - objectives, milestones, owners, due dates and progress - and flag what is late, unowned or stalled. Use when someone asks how a Success Plan is going, which objectives are behind, who owns what in a plan, or wants a status review of the plans on an account or portfolio.
---

# Success Plan review

Apply `gainsight-access` first. This skill only reads. To change a plan, use `success-plan-management`.

## Steps

1. Resolve the company with Resolve Customer, or scope a portfolio with Get Portfolio Filters.
2. Call Fetch Success Plan List with filters for company, owner, status and due date. Get Object Metadata for the Success Plan object, and for any objective, milestone or task object it relates to, to see which fields exist. Objectives are returned by the plan tool. Milestones and tasks depend on how your Gainsight is configured, so use them only if the metadata and tool output show them.
3. For each plan, collect name, type, status, owner, start and due dates, and every objective with its owner, due date and status. Page with Get Records.
4. Flag, with the record behind each flag:
   - Past due and not closed.
   - Due within 14 days and not started.
   - No owner, or an owner who no longer resolves with Resolve User.
   - No linked Timeline activity or CTA update in the last 60 days, using Fetch Timeline Activity List when the user asks about stalled work.
5. Present a table:

| Plan | Owner | Due | Status | Objectives done / total | Flags |
|---|---|---|---|---|---|

   Follow it with the objectives that need attention, each with owner and date.

## Rules

- If milestones aren't exposed by your Gainsight configuration, say so and review at objective level. Don't invent milestones.
- Progress is the count of objectives and tasks the records show as complete. Don't convert it to a percentage the records don't state.
- Offer `success-plan-management` for changes and `timeline-logging` to record a status update. Don't write from this skill.
