---
name: weekly-wrap
description: Answer questions about a rep's or team's sales week from Salesforce opportunity and calendar activity plus email, documents and Slack/Teams, scoped to what was asked: how the week went, what moved (wins, losses, advances, slips), or what closes next week. Use to review a week, prepare for Monday or draft an internal update.
---

# Weekly Wrap

## When to use this skill

- Reviewing a week, preparing for Monday, or drafting an internal weekly update.

## How to do it

1. Call `discover` for Opportunity and calendar-activity operations scoped to the past week.
2. Call `dispatch_readonly` to pull the week's opportunity and calendar activity.
3. Combine with email, documents, and Slack/Teams context if available.
4. Scope to what was asked: how the week went, what moved (wins, losses, advances, slips), or what closes next week.

## What to watch for

- Objects: Opportunity, Event.
- Read-only.
