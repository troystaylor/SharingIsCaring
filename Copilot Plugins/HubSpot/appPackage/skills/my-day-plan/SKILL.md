---
name: my-day-plan
description: Build a prioritized plan for today or this week from HubSpot through the MCP connector - overdue and due tasks, deals closing soon or going stale, open tickets waiting on you, upcoming meetings, and accounts showing buyer intent. Use when someone asks "what should I focus on", "plan my day", "what's due" or wants a start-of-week rundown.
---

# My day plan

Apply `hubspot-access` first. This skill is read-only. Offer follow-up changes through `crm-record-updates`.

## Steps

1. **Who and when.** Call `get_user_details` and `search_owners` to get the user's owner ID. Use their time zone. Default to today, or the current week if asked, and say which.
2. **Tasks.** Search tasks owned by the user that are not completed, with due date up to the end of the window. Split into overdue and due in the window. Include the associated record.
3. **Meetings.** Search meetings for the window, with the associated contact, company and deal.
4. **Deals.** Search the user's open deals closing in the next 14 days, plus open deals with no activity for 14 days. State the thresholds you used. Add amount, stage and the next open task.
5. **Tickets.** If the user can read tickets, find open tickets they own, oldest and highest priority first.
6. **Signals.** If `search_intent_signals` is listed, find the user's accounts with new signals in the last 7 days.

## Rank

Order by these rules, and show the rule beside each item:

1. Overdue tasks tied to an open deal or ticket.
2. Meetings today, with a one-line prep note and an offer to run `account-briefing`.
3. Deals closing in 7 days or stale for 14 days or more.
4. Tickets by priority and age.
5. Accounts with new signals and no recent touch.

## Output

A short numbered list, no more than ten items, each with the record link (type, ID, name), why it is here, and a suggested next action. End with a count of what didn't make the list and offer the full list.

## Don't

- Don't mark tasks complete, reassign them or reschedule them. Offer it and follow `hubspot-write-safety`.
- Don't pad the list. If there is little due, say so.
