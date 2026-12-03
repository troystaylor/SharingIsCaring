---
name: assign-target-to-sdr
description: Assign a Salesforce Lead or Contact to an active Agentforce Engagement Agent using target records and Agentforce agent definitions, after confirming both. Use to hand a prospect to Agentforce for automated qualification and email outreach.
---

# Assign Target To Sdr

## When to use this skill

- Asked to hand a Lead or Contact to an active Agentforce Engagement Agent for automated qualification or email outreach.

## How to do it

1. Call `discover` for the Lead/Contact record and for active Agentforce Engagement Agent definitions.
2. Call `describe` on the assignment operation to confirm required fields (target record, agent Id).
3. Call `dispatch_readonly` to confirm the target record and the chosen agent both exist and are active.
4. Present the target and agent to the user and get explicit confirmation before assigning.
5. Call `dispatch` to perform the assignment only after confirmation.

## What to watch for

- Objects: Lead, Contact, Agentforce Engagement Agent.
- Confirm both the record and the agent before writing. This is a destructive, user-attributed action.
- Never guess which agent to use if more than one is active; ask the user to pick.
