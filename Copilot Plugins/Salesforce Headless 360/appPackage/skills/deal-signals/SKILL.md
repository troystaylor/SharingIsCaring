---
name: deal-signals
description: Answer questions about the signals on a rep's open deals, scoped to what was asked: a weekly sweep of worrying and positive signals with the book health score, the health score alone, what is wrong with one account, or what to do about it, from Salesforce close dates, activity, next steps and forecast fields plus email, documents and Slack/Teams.
---

# Deal Signals

## When to use this skill

- Asked for a weekly sweep of signals across open deals, a book health score, or what's wrong with one account.

## How to do it

1. Call `discover` for close-date, activity, next-step, and forecast-category fields across the rep's open Opportunities.
2. Call `dispatch_readonly` to pull that data for the relevant book or account.
3. Compute a book health read from the signals and scope the answer to what was asked.

## What to watch for

- Object: Opportunity.
- Read-only.
- For a point-in-time pipeline shape instead of signals over time, use pipeline-review.
