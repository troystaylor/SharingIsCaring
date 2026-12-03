---
name: deal-slip-scenario
description: Answer which deals are slipping and what a slip costs, scoped to what was asked: which open deals are at risk of slipping and why, how much of the pipeline is at risk, or what happens to the number if a deal slips, shrinks or is lost, from Salesforce pipeline and forecast data plus an available quota, including the gap and substitutes.
---

# Deal Slip Scenario

## When to use this skill

- Asked which deals are at risk of slipping, how much pipeline is at risk, or what happens to the number if a deal slips, shrinks, or is lost.

## How to do it

1. Call `discover` for Opportunity pipeline and forecast-category operations.
2. Call `dispatch_readonly` to pull pipeline data and, if available, quota.
3. Model the requested scenario (slip, shrink, loss) against the forecast and identify substitute deals if relevant.

## What to watch for

- Object: Opportunity.
- Read-only. This is a what-if analysis, not a CRM change.
