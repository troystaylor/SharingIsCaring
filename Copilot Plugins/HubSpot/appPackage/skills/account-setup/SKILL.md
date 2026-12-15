---
name: account-setup
description: Check who is signed in to HubSpot and what the account looks like through the MCP connector - user and permissions, account details, brands, teams, job titles, seat counts and CRM onboarding status - and guide onboarding steps. Use when someone asks "which HubSpot account am I connected to", "what can I access", "what tools are available", or needs help getting a new HubSpot account set up.
---

# Account setup and orientation

Apply `hubspot-access` first.

## Tools

| Need | Tool |
| --- | --- |
| The signed-in user, their account, default brand, optional team and role | `get_user_details` |
| Teams, job titles, seat counts, timezone, currency, account type, brands | `get_organization_details` |
| What object types the user can read and write | `discover_hubspot_schema` |
| CRM onboarding status and next steps | `manage_onboarding` |
| Usage instructions for any tool | `tool_guidance` |

## Orientation

Answer "where am I connected" and "what can I do" with:

1. The user, account name or ID, account type, timezone and currency from `get_user_details` and `get_organization_details`.
2. The object types the user can read and write, from `discover_hubspot_schema`.
3. The areas this plugin covers, with a note that tool availability varies by subscription and permissions: CRM, reporting, segments, campaigns, marketing email, social, landing pages, content analytics, AEO, intent signals and conversations.
4. A note that website pages, blog posts and saved reports aren't available through this connector.

If the user can't see something they expect, check the account, then their permissions, then the connector's granted scopes, and say which you can and can't verify.

## Onboarding

Use `manage_onboarding` to assess the account's CRM onboarding status and walk through the next step. Do one step at a time, restate the goal, and confirm before any step that creates or changes data, as `hubspot-write-safety` describes. Offer the matching skill for each step, such as `crm-schema-admin` for properties and pipelines.

## Feedback

If the user wants to report a problem with the HubSpot MCP server, offer to use `submit_feedback`. Show the exact text first, remove personal and customer data from it, and send it only after a yes.
