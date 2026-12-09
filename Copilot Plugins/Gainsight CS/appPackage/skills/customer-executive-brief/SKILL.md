---
name: customer-executive-brief
description: Write a short executive brief on a customer from Gainsight CS - a few lines on health, plans, activity and what needs a decision - for a leader who has two minutes. Use when someone asks for an executive summary, a leadership update or a one-paragraph read on an account, or a brief for a senior sponsor.
---

# Customer executive brief

Apply `gainsight-access` first. This skill only reads. For the full working view, use `account-briefing`.

## Steps

1. Resolve the company with Resolve Customer.
2. Gather the minimum set:
   - Ask Scorecard for score, direction and the one or two measures that moved most.
   - Fetch Success Plan List for active plans and their status.
   - Fetch CTA List for open risk CTAs and anything overdue.
   - Fetch Timeline Activity List for the last 30 days, and note the latest meeting.
   - Run Query for ARR, renewal date and owner. Learn field names with Get Object Metadata.
3. Write the brief, in this shape and within about 150 words:

   - **Bottom line:** one sentence on where the account stands.
   - **Health:** score, direction, and the main driver.
   - **Plans and work in flight:** status in a sentence.
   - **Risks and asks:** up to 3 bullets, each stating the decision or help needed.
   - **Next milestone:** the next dated event, such as a renewal or plan due date.

4. Below the brief, list sources with record names and dates.

## Rules

- Lead with the conclusion. Skip a line that has no data instead of writing "none".
- Don't include contact personal details or full Timeline notes. Summarize them.
- State the date the data was read, since the brief will be forwarded.
- If the audience is external, tell the user that the brief contains internal health and risk information and should be reviewed before it is shared.
