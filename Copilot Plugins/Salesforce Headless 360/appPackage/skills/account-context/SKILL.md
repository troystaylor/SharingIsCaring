---
name: account-context
description: Answer questions about a company already in Salesforce, scoped to what was asked: a catch-up or overview, just the open deals, risks, stakeholders, what they own, or triggers to reach out. Use when asked to tell about, catch up on, or brief on an existing account. Not in CRM: research-prospect. Available Microsoft providers may supply these existing sources, such as Outlook email, Teams chats, and SharePoint/OneDrive files.
---

# Account Context

## When to use this skill

- Asked to catch up, brief, or get an overview on an existing Salesforce account.
- User wants just the open deals, risks, stakeholders, owned products, or outreach triggers for a known account, not a full plan.

## How to do it

1. Call `discover` for operations that retrieve Account, Opportunity, Contact, and recent Task/Event data for a named account (resultType `endpoint`, domain `platform`).
2. Call `describe` on the matched operations to confirm required parameters (Account Id or name).
3. Call `dispatch_readonly` to pull only what was asked: full overview, open deals, risks, stakeholders, or outreach triggers, not everything by default.
4. If Outlook, Teams, or SharePoint sources are available, blend in recent related email, chats, or files for added context.
5. Answer in the scope requested. Don't produce a full account plan here; route to account-plan if the user wants one.

## What to watch for

- Objects: Account, Opportunity, Contact, Task, Event.
- For a brand-new company not yet in Salesforce, use research-prospect instead.
- Read-only. Never writes.
