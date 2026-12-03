---
name: rep-context
description: Answer questions about a sales rep's own context, scoped to what was asked: where they stand this quarter, their recent activity trend, their open deals, or their quota attainment, from Salesforce opportunities, tasks and events (plus quota data when available). Use when the person named is an internal rep, not a customer contact.
---

# Rep Context

## When to use this skill

- The person named is an internal sales rep, not a customer contact.
- Asked where a rep stands this quarter, their activity trend, open deals, or quota attainment.

## How to do it

1. Call `discover` for Opportunity, Task, and Event operations scoped to the named rep.
2. Call `dispatch_readonly` to pull the rep's opportunities, tasks, events, and quota data if available.
3. Scope the answer to what was asked about that rep.

## What to watch for

- Objects: Opportunity, Task, Event.
- Read-only.
- Confirm the named person is internal, not a customer; route to account-context or call-prep if not.
