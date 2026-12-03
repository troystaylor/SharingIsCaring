---
name: daily-briefing
description: Answer what needs the rep today, scoped to what was asked: a full morning rundown, the #1 move, the next call, slipping deals, or what's closing soon, from Salesforce events, near-term and overdue deals, commitments, and unread customer email. Schedule-only requests: calendar-events.
---

# Daily Briefing

## When to use this skill

- Asked what needs the rep today: a full morning rundown, the #1 move, the next call, slipping deals, or what's closing soon.
- For calendar only, use calendar-events instead.

## How to do it

1. Call `discover` for today's Events, near-term/overdue Opportunities, open Tasks/commitments, and unread email.
2. Call `dispatch_readonly` across those sources for today's window.
3. Scope the answer to exactly what was asked: full rundown vs. one specific slice (next call, slipping deals, etc.).

## What to watch for

- Objects: Event, Opportunity, Task.
- Read-only.
- Pull from Outlook email if available for the unread-email slice.
