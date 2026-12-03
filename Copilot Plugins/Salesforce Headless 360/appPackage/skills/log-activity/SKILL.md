---
name: log-activity
description: Draft and, after confirmation, log a completed Salesforce Task (or an open follow-up Task) from a user's summary or transcript and the matched account, opportunity, contact or lead. Use when recording a past call, meeting or email exchange, or a follow-up to-do. For existing timelines, use query-activity-history.
---

# Log Activity

## When to use this skill

- Recording a past call, meeting, or email exchange as a completed Task.
- Logging a follow-up to-do.
- For reviewing an existing timeline instead of creating an entry, use query-activity-history.

## How to do it

1. Call `discover` for Task-logging operations and the matching Account/Opportunity/Contact/Lead record.
2. Call `dispatch_readonly` to confirm the matched record exists and is correct.
3. Draft the Task (completed or open follow-up) from the user's summary or transcript.
4. Present the draft Task for confirmation.
5. Call `dispatch` to log the Task only after the user confirms.

## What to watch for

- Object: Task.
- Always confirm before writing; never log an activity silently.
