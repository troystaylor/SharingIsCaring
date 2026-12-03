---
name: event-invite-list
description: Build a prioritized customer invite list for an event from Salesforce Contact, Account and Opportunity data, ranked by location and ideal-customer-profile fit. Use to plan an event guest list, choose which customers to invite near a city or region, or prioritize contacts by title, segment, revenue or open-opportunity signal.
---

# Event Invite List

## When to use this skill

- Planning an event guest list or choosing which customers to invite near a city or region.
- Prioritizing contacts by title, segment, revenue, or open-opportunity signal.

## How to do it

1. Call `discover` for Contact, Account, and Opportunity operations filterable by location.
2. Call `dispatch_readonly` scoped to the event's location and the requested ranking signals.
3. Present a ranked invite list with the reasoning for the ranking.

## What to watch for

- Objects: Contact, Account, Opportunity.
- Read-only.
