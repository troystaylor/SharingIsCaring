---
name: data-quality-audit
description: Audit HubSpot CRM data quality through the MCP connector - records missing key properties, likely duplicates, contacts with no company, deals with no owner, amount or close date, stale records, and inconsistent values - then propose confirmed fixes. Use when someone asks to clean up the CRM, check data health, or prepare records for reporting or a campaign.
---

# CRM data quality audit

Apply `hubspot-access` first. The audit is read-only. Fixes follow `crm-record-updates` and `hubspot-write-safety`.

## Steps

1. **Scope.** Confirm the object (contacts, companies, deals or tickets), the owner or team, and the period. Ask which properties matter most, or default to the standard ones: for contacts email, name, company and lifecycle stage, for companies name, domain and owner, for deals owner, amount, close date, pipeline and stage.
2. **Confirm properties.** Use `search_properties` for the internal names. Don't guess.
3. **Measure completeness.** Use `query_crm_data` (read `tool_guidance` first) to count total records and records missing each property. Report counts and percentages.
4. **Find duplicates.** Group by email for contacts and by domain for companies using SQL aggregation where it works, and `search_crm_objects` otherwise. Near-duplicates by name are only candidates. Say so.
5. **Find structural issues.** Contacts with no associated company, deals with no associated contact or company, deals past their close date and still open, and records with no activity in a stated period. Where association traversal isn't possible, use the records' association properties or sample and say it is a sample.
6. **Find inconsistencies.** Compare values of an enumeration or free-text property such as country or job title, and list variants that mean the same thing.

## Output

- A scorecard: check, count, share of records, severity (high, medium, low).
- The top ten worst records for each high-severity check, with IDs.
- A fix plan in the order that helps most, with what needs a human decision, such as which duplicate to keep.
- Scope and caveats: sampled checks, paged results.

## Fixes

Offer to fix in batches of 10 or fewer. Preview each batch, get a yes, update with `manage_crm_objects`, and verify. The connector can't merge or delete records. For duplicates, list the pairs, say which looks more complete and why, and send the user to HubSpot's merge tool.

## Don't

- Don't treat an empty optional property as an error unless the user said it matters.
- Don't overwrite a value to normalize it without showing each change.
