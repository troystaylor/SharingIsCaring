---
name: close-plan
description: Build a dated mutual action plan and customer-facing business case from Salesforce opportunity data plus transcripts, email, documents, and Slack/Teams, scoped to what was asked: whether the close date holds, the path to signature and who owns each step, or why buy and why now. Use to test the close date, map the path to signature, or quantify return.
---

# Close Plan

## When to use this skill

- Asked whether a close date holds, for a path-to-signature plan, or for a why-buy/why-now business case.

## How to do it

1. Call `discover` for Opportunity fields (close date, stage, amount) and related activity/contact data.
2. Call `dispatch_readonly` to pull opportunity data plus any available transcripts, email, documents, or Slack/Teams context.
3. Scope the output to what was asked: close-date test, mutual action plan with owners and dates, or the business case/ROI narrative.
4. Present a dated plan or business case as requested.

## What to watch for

- Object: Opportunity.
- Read-only. Produces a plan or document, doesn't log it to Salesforce unless the user separately asks via log-activity.
