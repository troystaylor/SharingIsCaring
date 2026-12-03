---
name: call-follow-up
description: Create a customer follow-up email and internal recap from a meeting transcript plus Salesforce account and opportunity history, scoped to what was asked: the customer email, the internal recap, or the Salesforce updates. Use after a customer call to capture decisions, commitments, objections, open questions, next steps, and proposed CRM updates.
---

# Call Follow Up

## When to use this skill

- After a customer call, asked for a follow-up email, an internal recap, or CRM updates.
- The user may want just one of the three outputs; scope to what was asked.

## How to do it

1. Call `discover` for the relevant Account/Opportunity/Contact history operations.
2. Call `dispatch_readonly` to pull account and opportunity history for context.
3. From the meeting transcript plus that history, draft whichever outputs were requested: customer email, internal recap, and/or proposed Salesforce field updates (decisions, commitments, objections, next steps).
4. Present proposed Salesforce updates for confirmation before writing anything.
5. Call `dispatch` only after the user confirms the proposed updates.

## What to watch for

- Objects: Account, Opportunity, Task.
- Only the draft outputs are free; any Salesforce write needs confirmation.
- Scope output to exactly what was asked; don't produce all three unprompted.
