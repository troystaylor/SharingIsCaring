---
name: account-handoff
description: Write a transition summary for a Gainsight CS account when a new CSM takes it over - history, health, open commitments, Success Plans, key contacts and risks - or list the accounts changing hands. Use when someone is leaving an account, inheriting one, or asks for a handoff or account transition document.
---

# Account handoff

Apply `gainsight-access` first. This skill only reads.

## Steps

1. Resolve the company (or relationship) with Resolve Customer. For several accounts, scope with Resolve User for the outgoing CSM and Run Query on Company for accounts they own, then do the steps below for the ones the user picks. Page with Get Records.
2. Gather:
   - Run Query for the account's owner, ARR, renewal date and stage. Learn field names with Get Object Metadata.
   - Ask Scorecard for the current score, measures and trend.
   - Fetch CTA List for all open CTAs, with tasks and due dates.
   - Fetch Success Plan List for active plans, objectives and owners.
   - Fetch Timeline Activity List for the last 6 months, noting the last meeting and the last executive contact.
   - Fetch Customer Contacts for roles and titles.
   - Ask Staircase, if available.
3. Write the handoff:

| Section | Content |
|---|---|
| Snapshot | Owner, ARR, renewal date, stage, health |
| Open commitments | Open CTAs and Success Plan objectives with dates and owners. Overdue first |
| Risks | Falling measures and risk CTAs, in plain words |
| Relationship | Contacts by role, who the champion and sponsor are if the records say so, and the last time each was contacted |
| Recent history | The 5 most important Timeline entries |
| What I couldn't find | Gaps such as no sponsor contact or no activity in 60 days |
| First 30 days | Up to 5 suggested actions for the new owner |

## Rules

- Only state what the records show. Don't describe personality, preferences or private opinions of customer contacts unless a Timeline note says it, and then quote it.
- Offer `timeline-logging` to record the handoff on the Timeline, and `cta-management` to reassign CTAs. The connector's write tools don't change company fields, so reassigning the account owner itself has to be done in Gainsight. Say so.
