---
name: account-briefing
description: Prepare a one-page briefing on a HubSpot company or contact - profile, owner, open deals and tickets, recent calls, emails, meetings and notes, conversation threads, buyer intent signals and open tasks. Use before a customer meeting, a handoff, a renewal or a first call, or when someone asks "what's going on with this account".
---

# Account briefing

Apply `hubspot-access` first.

## Steps

1. **Find the record.** Search for the company by name or domain, or the contact by email or name, with `search_crm_objects`. If more than one record matches, list them and ask which one.
2. **Profile.** Read the record with `get_crm_objects`: name, domain, industry, lifecycle stage, owner, key custom properties. Resolve the owner with `search_owners`.
3. **Commercial picture.** Find associated deals, tickets, quotes and subscriptions. Show open deals with amount, stage and close date, and open tickets with priority and age.
4. **Recent activity.** Find the last calls, meetings, emails, notes and tasks for the record, newest first. Note the date of the last customer-facing touch and any overdue tasks.
5. **Conversations and content.** If it helps, use `search_conversations` and `search_communications` (see `conversation-search`) for recent threads and transcripts that mention the account.
6. **Signals.** Use `search_intent_signals` for the company if the tool is listed.
7. **Contacts.** For a company, list the main associated contacts with role and last activity.

## Output

Use this layout and keep it to one page:

- **Snapshot**: who they are, owner, lifecycle stage, health or priority if a property holds it.
- **Open business**: deals and tickets.
- **Recent activity**: five or fewer bullets with dates.
- **Risks and gaps**: no recent touch, overdue tasks, stalled deal, unresolved ticket, missing key contact.
- **Suggested next steps**: two or three, each tied to a fact above.
- **Sources**: record links as type, ID and name.

## Don't

- Don't state a fact the tools didn't return. Mark a missing property "not set".
- Don't create tasks or notes from a briefing. Offer them and follow `crm-record-updates`.
