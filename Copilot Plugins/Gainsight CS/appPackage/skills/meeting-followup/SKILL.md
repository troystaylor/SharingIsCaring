---
name: meeting-followup
description: Turn customer meeting notes or a transcript into one reviewed batch of Gainsight CS updates - a Timeline activity, risk or opportunity CTAs with tasks, and Success Plan changes - approved together. Use when someone pastes meeting notes, says "log this call and create the follow-ups", or wants action items from a customer meeting captured in Gainsight.
---

# Meeting follow-up

Apply `gainsight-access` first and `gainsight-write-safety` for every write.

## Steps

1. **Identify the account.** Resolve the company or relationship with Resolve Customer from the notes or the user's words. Confirm if there is more than one match.
2. **Read the context.** So you don't duplicate, call Fetch CTA List (open CTAs), Fetch Success Plan List (active plans) and Fetch Timeline Activity List (the last 14 days) for that account.
3. **Extract from the notes.** List, with the sentence each one came from:
   - Summary, attendees, decisions.
   - Risks and opportunities.
   - Action items with an owner and a date. Mark an owner or date as "not stated" instead of inventing it.
   - Anything that changes an existing Success Plan objective.
4. **Draft the batch** and show it as one list:

| # | Record | Action | Key fields |
|---|---|---|---|
| 1 | Timeline activity | Create | Type, subject, date, note |
| 2 | CTA | Create or update | Type, name, priority, owner, due date, tasks |
| 3 | Success Plan | Update | Objective, owner, date or status change |

   Learn field names and values with Get Object Metadata, Get Picklist Values and Get Activity Types Config. Resolve owners with Resolve User. Put an existing CTA or plan in the list as an update rather than a duplicate.
5. **Confirm once.** Ask the user to approve the batch, or to remove or edit rows by number. Cap the batch at 10 records. If it is longer, split it into batches.
6. **Write.** Create the Timeline activity first so the CTA and tasks can refer to it. Then call Manage Cockpit Actions and Manage Success Plan Actions for the approved rows, one call per record. Stop and report if a call fails, and don't retry blindly.
7. **Verify.** Re-read what you wrote and give a closing list of each record with its name, ID and link.

## Rules

- Anything a customer said that is sensitive, such as legal, pricing or personal information, goes in only if the user approves the exact text.
- Don't create CTAs for vague remarks. List them as "possible follow-ups" for the user to decide.
