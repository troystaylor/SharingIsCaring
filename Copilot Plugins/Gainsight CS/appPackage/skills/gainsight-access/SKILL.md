---
name: gainsight-access
description: Shared rules for every call through the Gainsight CS MCP connector - resolve the company, relationship or user first, learn field names from metadata, scope to the user's portfolio, page through results, handle tools your Gainsight admin turned off, and cite sources. Use whenever a task needs Gainsight CS data, before running any other Gainsight skill.
---

# Gainsight CS access

Apply this skill before any Gainsight call. The other Gainsight skills assume it.

## What the connector offers

Tools come in three groups. Look them up by name or description in the live tool list, because your Gainsight admin can turn off any read or write tool under **Administration > AI Settings > AI Tool Management**.

| Group | Tools | Always available |
|---|---|---|
| Core | Resolve Customer, Resolve User, Get Object Metadata, Get Picklist Values, Get Activity Types Config, Get Records | Yes |
| Read | Ask Scorecard, Ask Staircase, Fetch CTA List, Fetch Customer Contacts, Fetch Report Data, Fetch Success Plan List, Fetch Timeline Activity List, Get Portfolio Filters, Report Search, Run Query | No |
| Write | Create Timeline Activity, Update Timeline Activity, Manage Cockpit Actions, Manage Success Plan Actions | No |

Ask Staircase works only for tenants that have both Gainsight CS and Staircase AI.

## Before any other call

1. **Resolve the company or relationship.** Call Resolve Customer with the name the user gave. Use the returned identity (the GSID) in every later call. If several records match, list them with name and any distinguishing field and ask which one. Never guess a GSID.
2. **Resolve people.** Call Resolve User for any owner, CSM or assignee named by the user and use the returned GSID. "Me" or "my" means the signed-in user, so call Get Portfolio Filters instead of resolving a name.
3. **Learn the fields.** Before filtering or writing on an object, call Get Object Metadata for the real field names, data types and lookups. For picklist fields (stage, status, type, priority), call Get Picklist Values and use the returned values exactly. For Timeline, call Get Activity Types Config for the available activity types and their custom fields.
4. **Company or relationship.** Many tools act at either level. If the user's account has relationships, ask which level they mean when it changes the answer.

## Paging and counts

- Use Get Records to fetch the next page of a previous query or tool call.
- Report a count only from a total the tool returns or after paging to the end. Otherwise say "at least N" and state how many pages you read.
- Prefer a narrow filter to a wide fetch and page. Don't pull every record when the user asked about one account.

## Permissions and unavailable tools

The connector runs as the signed-in user. Gainsight returns only what that user can see and change, and the OAuth app's scope (read or read_write) caps what the connection can do.

- If a tool the task needs is missing from the tool list, say your Gainsight admin has it turned off or the Gainsight OAuth app is read-only, and which task you can't complete. Offer what the active tools can do.
- If a call returns empty or denied, say it can mean no matching record, no permission, or an inactive object. Don't retry with guessed identifiers or a broader query to get around it.
- If the connection says it has expired, ask the user to sign in to Gainsight again.
- After an admin changes tools, users may need to reconnect before the change shows up.

## Don't do

- Delete records, change company fields, change scorecards or change admin configuration. The server doesn't support these. Decline and point the user to Gainsight.
- Create or update anything without following `gainsight-write-safety`.

## Cite sources

For each fact, name the Gainsight record it came from: company or relationship name, scorecard measure and date, CTA name and ID, Success Plan name, Timeline activity subject and date, report name, or contact name. Include a link when the tool returns one. End each answer with a short Sources list, and say when data may be stale (for example the last scorecard calculation date).
