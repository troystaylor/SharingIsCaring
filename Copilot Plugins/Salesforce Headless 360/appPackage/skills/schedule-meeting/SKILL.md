---
name: schedule-meeting
description: Book a customer meeting from calendar availability and Salesforce account, contact and opportunity data, then log the confirmed event in Salesforce, scoped to what was asked: the scheduling email with proposed times, or the Salesforce event to save. Use to find times, draft an invitation, schedule a follow-up, demo or review, or place a call on the calendar. Available Microsoft providers may supply these existing sources, such as Outlook calendar and email.
---

# Schedule Meeting

## When to use this skill

- Finding times, drafting an invitation, scheduling a follow-up, demo, or review, or placing a call on the calendar.

## How to do it

1. Pull calendar availability from Outlook and the Account/Contact/Opportunity context from Salesforce via `dispatch_readonly`.
2. Propose times and draft the scheduling email, or prepare the Salesforce Event to save.
3. Scope to what was asked: just the email, or the Salesforce event.
4. Get confirmation, then call `dispatch` to save the confirmed Event in Salesforce.

## What to watch for

- Object: Event.
- Requires Outlook calendar/email access.
- Confirm before writing the Event.
