---
name: timeline-logging
description: Search and summarize the Gainsight CS customer Timeline, and log or update calls, meetings, emails, updates and milestones. Use when someone wants to log a meeting summary or call notes against an account, update a previous Timeline entry, or review what was logged for an account.
---

# Timeline logging

Apply `gainsight-access` first. Apply `gainsight-write-safety` before creating or updating an activity.

## Review the Timeline

1. Resolve the company with Resolve Customer.
2. Call Fetch Timeline Activity List with a date range, activity type, author or search text. Search is semantic, so use plain phrases such as "pricing concern" or "executive sponsor change".
3. Summarize by date, newest first, with type, subject, author and a one-line takeaway. Quote the subject exactly, and say how many entries you read.

## Log an activity

1. Call Get Activity Types Config and offer only the types it returns. Note required custom fields for the chosen type.
2. Gather: company or relationship, activity type, date and time, subject, and notes. If the user pastes a meeting transcript or rough notes, turn them into a short structured note: attendees, key points, decisions, and follow-ups with owners. Mark anything you inferred rather than read.
3. Look for an existing activity of the same type and date on that company, and offer to update it instead.
4. Show the full subject and note, confirm per `gainsight-write-safety`, then call Create Timeline Activity.
5. Offer a follow-up CTA through `cta-management` when the note contains a risk or an action. Don't create it unprompted.

## Update an activity

1. Find the entry with Fetch Timeline Activity List and show its current subject and notes.
2. Show the proposed new text beside the current text, confirm, then call Update Timeline Activity. It patches only the fields you send.

Timeline entries can be created at company, relationship, Success Plan and CTA level, but not at scorecard level.
