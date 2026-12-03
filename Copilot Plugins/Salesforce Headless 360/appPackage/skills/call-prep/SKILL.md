---
name: call-prep
description: Build a call brief from Salesforce meeting, account, opportunity, contact, and activity data plus email, documents, and Slack/Teams. Use before a customer meeting to understand attendees, deal history, open threads, and discovery needs; rep one-on-one: rep-context. Available Microsoft providers may supply these existing sources, such as Outlook email, Teams chats, and SharePoint/OneDrive files.
---

# Call Prep

## When to use this skill

- Before a customer meeting, asked to prepare on attendees, deal history, open threads, or discovery needs.
- For a rep's own one-on-one prep, use rep-context instead.

## How to do it

1. Call `discover` for Account, Opportunity, Contact, and Activity operations for the meeting's account/attendees.
2. Call `dispatch_readonly` to pull meeting-relevant Salesforce data.
3. If Outlook, Teams, or SharePoint sources are available, pull related email, chats, and documents for the same attendees/account.
4. Synthesize into a brief covering attendees, deal history, open threads, and discovery needs.

## What to watch for

- Objects: Account, Opportunity, Contact, Task, Event.
- Read-only.
- This is for an external customer meeting, not an internal rep check-in.
