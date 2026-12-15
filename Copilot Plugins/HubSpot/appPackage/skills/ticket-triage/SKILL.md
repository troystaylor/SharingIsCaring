---
name: ticket-triage
description: Triage HubSpot support tickets through the MCP connector - open tickets by priority, age and pipeline stage, SLA and response risk, a read of each ticket's conversation, and confirmed status or owner updates. Use when someone on a support team asks what needs attention, which tickets are at risk, or wants a ticket summarized or updated.
---

# Ticket triage

Apply `hubspot-access` first. Changes follow `hubspot-write-safety` and use `manage_crm_objects`.

## Steps

1. **Scope.** Confirm whose tickets (the user, a team, or all), the pipeline, and the window. Check with `discover_hubspot_schema` that the user can read tickets, and get the ticket pipeline and stage IDs, including which stages are closed.
2. **Pull open tickets.** Use `search_crm_objects` with filters on pipeline, stage, owner and create date. Include priority, subject, category, create date, last modified date and owner. Use `query_crm_data` for counts by stage, priority or age.
3. **Score risk.** Rank by priority, then age. Flag tickets with no owner, no update for 3 days or more (state your threshold), a high priority waiting in a new stage, or an SLA or due-date property that has passed or is within a day. Only use SLA properties the account actually has.
4. **Read the thread.** For the top tickets, read the associated conversation with `search_conversations` and prior communications with `search_communications`. Summarize in two lines: what the customer wants, what has been tried, who is waiting on whom. Read `get_conversation_channel_metadata` first if you need to filter by inbox.
5. **Find related context.** Check the customer's other open tickets and open deals so the owner knows if a renewal or large account is affected.

## Output

- **Queue summary**: counts by stage and priority, oldest open ticket, count unowned.
- **Needs attention now**: up to ten tickets with ID, subject, priority, age, why flagged and a suggested next action.
- **Per-ticket brief** on request: customer, issue, history, next step, draft reply the user can edit.

## Changes

Offer owner assignment, status or stage changes, priority changes and notes. Preview each, get a yes, apply with `manage_crm_objects`, and verify. Closing a ticket needs a separate explicit yes. The connector doesn't send replies to customers, so give the user draft text to send from HubSpot.

## Privacy and limits

If Sensitive Data is on, conversation content may be blocked. Say so and work from ticket properties alone. Conversation access can be restricted by inbox, so the user sees only their own.

## Don't

- Don't promise a resolution time.
- Don't paste long customer messages. Quote briefly with the date and channel.
