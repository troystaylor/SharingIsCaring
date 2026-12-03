---
name: calendar-events
description: Show a schedule from Salesforce Event data with local times, subjects, locations, and linked contacts, accounts or deals, scoped to what was asked. Use to review today's calendar, upcoming meetings, or a past or future schedule; for a broader morning rundown, use daily-briefing.
---

# Calendar Events

## When to use this skill

- Asked to review today's calendar, upcoming meetings, or a schedule for a past or future window.
- For a broader morning rundown across deals and email, route to daily-briefing instead.

## How to do it

1. Call `discover` for Event operations scoped to the requested time window.
2. Call `describe` to confirm time zone and related-record fields (Contact, Account, Opportunity).
3. Call `dispatch_readonly` to pull Events in the window, with subjects, locations, and linked records.
4. Present times converted to the user's local time zone.

## What to watch for

- Object: Event.
- Read-only.
- Don't expand into deal or email status; that's daily-briefing's job.
