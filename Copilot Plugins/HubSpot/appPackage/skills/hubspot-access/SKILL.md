---
name: hubspot-access
description: Shared rules for every call through the HubSpot MCP connector - confirm the signed-in user and account, check which object types and tools are available, read tool_guidance before an unfamiliar tool, respect request limits and pagination, handle denied or missing access, and cite sources. Use whenever a task needs HubSpot data, before running any other HubSpot skill.
---

# HubSpot MCP access

Apply this skill before any HubSpot call. The other HubSpot skills assume it.

## Bootstrap

1. Call `get_user_details` once per task when the answer depends on "me", "my deals" or "my team". It returns the user, the account and the default brand. Don't call it again for every step.
2. Call `discover_hubspot_schema` before you read or write an object type you haven't used in this task. It returns the type names, pipelines, stages and whether the user can read or write each type. Never guess an object type name, pipeline ID, stage ID or custom object name.
3. For owners, call `search_owners`. Owner IDs and user IDs are different. A deal owner is an owner ID.
4. For properties, call `search_properties` to find the internal name, then `get_properties` for the specific names you need. Don't fetch every property of an object, because the response is large.

## Tools differ by account and connector

The tool list depends on the user's HubSpot subscription, permissions and account configuration. Use only tools the connector lists. If a task needs a tool that isn't listed, say so and name what is missing.

This plugin connects through a custom MCP connector. HubSpot doesn't offer these tools to custom connectors, so don't expect them:

- `manage_website_page`, `manage_blog_post` and `render_asset`. Website pages and blog posts can't be created, edited or published here, and there is no preview card.
- `manage_saved_reports`. Use `query_crm_data` for reporting, and tell the user to save the report in HubSpot.

## Read tool guidance first

Call `tool_guidance` with the tool names before the first use of any of these: `query_crm_data`, `get_campaign_attribution_reports`, `read_campaign_data`, any association or association label operation in `manage_crm_objects`, and any tool you haven't used in this task. It returns the required parameters and how tools work together. Use the parameter names it returns. Don't invent parameters.

## Limits

- `search_crm_objects`: up to 5 filter groups with 6 filters each. Filters in a group are AND, groups are OR. Up to 200 results per page.
- `get_crm_objects`: up to 100 IDs per request.
- `search_owners`: up to 100 results.
- `search_properties`: up to 5 keywords per request.
- The server has no bulk import or export. For large datasets, tell the user to use HubSpot's import and export tools.
- Calls count against the account's API rate limits. If a call returns 429, stop, tell the user, and don't retry in a loop.
- `search_crm_objects` is a keyword and filter search, not a semantic search. Use filters for exact criteria.

## Paging and counts

Ask for a bounded page and follow the next-page token until you have enough or reach a cap you state. Report a count only from a total the tool returns or after paging to the end. Otherwise say "at least N".

## Access denied or empty

An empty result, 401 or 403 can mean the user lacks permission, the connector wasn't granted a scope, the account's subscription doesn't include the feature, or Sensitive Data is on (conversation data is blocked through the MCP server). Say which of these it could be and that you can't tell from here. Don't retry with guessed IDs or a wider query to get around it. If a new scope is needed, tell the user to reconnect the HubSpot connector and grant it, or ask a HubSpot Super Admin.

## Cite sources

Every record you mention gets its object type, record ID, name and a "last modified" date if the tool returned one. For analytics, state the date range and the tool that produced it. End each answer with a Sources list. Any change also follows `hubspot-write-safety`.
