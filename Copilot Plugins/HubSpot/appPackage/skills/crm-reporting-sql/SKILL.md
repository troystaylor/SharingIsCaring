---
name: crm-reporting-sql
description: Answer aggregate questions about HubSpot CRM data with SQL through the MCP connector - counts, sums, averages, group-by and top-N across objects such as deals, contacts, companies and tickets. Use when someone asks "how many", "total", "average", "by owner", "by stage", "by month" or wants a CRM report or chart-ready numbers.
---

# CRM reporting with SQL

Apply `hubspot-access` first. This skill uses `query_crm_data`.

## Steps

1. Call `tool_guidance` for `query_crm_data` before the first query. It describes the SQL dialect and its limits.
2. Call `discover_hubspot_schema` to confirm the object type, then `search_properties` to confirm every internal property name you will use. Never guess a column.
3. Write one query for one question. Filter, aggregate and sort in SQL.
4. Run it, check the result against the question, and say what you computed.

## Limits to design around

`query_crm_data` has no joins, column aliases, subqueries, association traversal or currency conversion. When a question needs those:

- Split it into several queries and combine the results yourself, and say you did.
- For a relationship such as "deals by company industry", query the child records with the property that holds the link, or use `search_crm_objects` plus `get_crm_objects` and aggregate the results yourself.
- Report amounts in the currency the account stores. If the data mixes currencies, say the totals aren't converted.

## Output

- A small table with the grouping, the measure and the period.
- The exact filters: object, date range, pipeline, owner.
- One sentence on what the numbers mean, and one on any caveat such as mixed currencies or a missing property value.
- Offer a chart-ready table. If the user wants a saved HubSpot report, tell them to save it in HubSpot, because saved reports aren't available through this connector.

## Don't

- Don't present a sample as the whole population. If the result was paged or capped, say so.
- Don't invent a metric the data can't support, such as win rate without a closed-lost count.
