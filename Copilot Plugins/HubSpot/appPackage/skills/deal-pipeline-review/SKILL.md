---
name: deal-pipeline-review
description: Review a HubSpot deal pipeline for a person, team or period - open pipeline by stage, deals closing soon, stalled or past-due deals, missing next steps, and won and lost trends. Use for pipeline reviews, forecast prep, "what should I focus on this week", and one-on-one deal inspections.
---

# Deal pipeline review

Apply `hubspot-access` first.

## Steps

1. **Scope.** Confirm the owner (use `get_user_details` for "me", or `search_owners` for a person), the pipeline, and the period. If the user gave none, default to the user's open deals in all pipelines and say so.
2. **Pipeline map.** Call `discover_hubspot_schema` for the deal pipelines and stage IDs, and which stages are closed won and closed lost.
3. **Pull deals.** Use `search_crm_objects` for deals with filters on owner, pipeline, stage and close date. Page to the end or state a cap.
4. **Totals.** For totals by stage or owner, prefer `query_crm_data` (see `crm-reporting-sql`) over summing pages by hand.
5. **Inspect risk.** For the top deals by amount or nearest close date, check the last activity date, the next open task, the associated contacts and any open tickets. Use `get_crm_objects` and an activity search.
6. **Won and lost.** For a trend, compare closed won and closed lost over the same length of period, and say how many deals each number is based on.

## Output

- **Summary**: open deal count and amount, weighted amount only if a probability property exists, and the period.
- **By stage**: count and amount.
- **Closing soon**: deals due in the window, with amount, stage, owner and last activity date.
- **At risk**: close date passed, no activity in 14 days (say the threshold you used), no next task, single-threaded (one contact), or amount or close date missing.
- **Focus list**: three to five deals with the reason and one suggested action each.
- **Sources**: deal IDs and names.

## Don't

- Don't compute a forecast the data can't support. If there is no probability or forecast category property, report unweighted totals and say so.
- Don't change a stage, amount or close date from a review. Offer it and follow `crm-record-updates`.
