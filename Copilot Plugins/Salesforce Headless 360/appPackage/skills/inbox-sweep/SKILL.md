---
name: inbox-sweep
description: Answer what in the inbox needs the rep, scoped to what was asked: a full sweep, only the threads that need a reply, or a reply to one thread, as a prioritized response queue and email drafts from unread threads, sent-mail voice patterns and Salesforce account and opportunity context. Use when sweeping or triaging an inbox, finding messages needing replies or drafting several customer responses. Available Microsoft providers may supply these existing sources, such as Outlook sent mail and inbox.
---

# Inbox Sweep

## When to use this skill

- Sweeping or triaging an inbox, finding threads that need a reply, or drafting several customer responses at once.
- For one single outreach instead of a sweep, use draft-outreach.

## How to do it

1. Pull unread email threads and the user's sent-mail voice patterns from Outlook if available.
2. Call `discover` and `dispatch_readonly` for the Salesforce account/opportunity context tied to each thread's sender.
3. Prioritize threads needing a reply and draft responses matching the user's voice.
4. Scope to what was asked: full sweep, just the threads needing replies, or one specific thread.

## What to watch for

- Requires Outlook sent mail and inbox access.
- Produces a prioritized queue and drafts; no Salesforce write.
