---
name: draft-outreach
description: Create a personalized email draft from Salesforce contact, account, opportunity and activity data plus prior email, documents and Slack/Teams. Use when starting, following up with or re-engaging one prospect or customer. For batch inbox replies, use inbox-sweep. Available Microsoft providers may supply these existing sources, such as Outlook email, Teams chats, and SharePoint/OneDrive files.
---

# Draft Outreach

## When to use this skill

- Starting, following up with, or re-engaging one prospect or customer by email.
- For batch inbox replies instead of one outreach, use inbox-sweep.

## How to do it

1. Call `discover` for the Contact/Account/Opportunity and activity history for the one recipient.
2. Call `dispatch_readonly` to pull that context plus prior email if available.
3. Draft a personalized email using the gathered context and the user's own voice profile if one exists.
4. Present the draft for review; don't send automatically.

## What to watch for

- Objects: Contact, Account, Opportunity.
- Produces a draft only; no Salesforce write unless the user separately asks to log it.
