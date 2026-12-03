---
name: query-activity-history
description: Build an interaction timeline from closed Salesforce Tasks and Events on one Account, Contact, Lead or Opportunity, with dates, people and notes, scoped to what was asked: the cadence and gaps, the individual activities, or just the last touch. Use when inspecting what happened on a record or reviewing its activity. To create an entry, use log-activity.
---

# Query Activity History

## When to use this skill

- Inspecting what happened on a record or reviewing its activity timeline.
- To create a new activity entry instead, use log-activity.

## How to do it

1. Call `discover` for closed Task and Event operations on the named Account/Contact/Lead/Opportunity.
2. Call `dispatch_readonly` to pull the closed activities with dates, people, and notes.
3. Scope to what was asked: cadence and gaps, the individual activities, or just the last touch.

## What to watch for

- Objects: Task, Event.
- Read-only.
