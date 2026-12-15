---
name: crm-record-search
description: Find and read HubSpot CRM records and activities through the MCP connector - filter and sort with search_crm_objects, fetch records by ID, resolve properties and owners, and read associated activities. Use when someone asks to find, list or look up contacts, companies, deals, tickets, leads, appointments, projects, custom objects, calls, emails, meetings, notes or tasks.
---

# CRM record search

Apply `hubspot-access` first.

## Steps

1. **Resolve the object type.** Call `discover_hubspot_schema` for the type the user named, including custom objects. Confirm the user can read it.
2. **Resolve properties.** Use `search_properties` with up to 5 keywords to find internal names for the fields in the question. Use `get_properties` only for the specific names you need, for example the enumeration values of a status field.
3. **Resolve owners and stages.** For "my" or a named person, call `search_owners`. For stage names, use the pipeline and stage IDs from `discover_hubspot_schema`.
4. **Search.** Call `search_crm_objects` with filter groups, a text query only when the user gave free text, a sort and a page size. Put AND conditions in one group and OR alternatives in separate groups. Stay inside 5 groups with 6 filters each.
5. **Fetch details.** When you have IDs and need more properties, call `get_crm_objects` with up to 100 IDs.
6. **Activities.** Calls, emails, meetings, notes and tasks are searchable as object types. Filter by associated record or time range, and sort by date.
7. **Segments.** To list a segment's members, use `query_segments` (see `segment-management`).

## Output

- Show a table with the fields the user asked for. Add ID, owner and last modified date by default.
- State the filters you applied in plain words, and the number of records returned, with "at least N" if more pages exist.
- If nothing matches, say what you filtered on and suggest one way to broaden it. Don't widen it silently.

## Don't

- Don't use text queries for exact matches such as email, domain or ID. Use filters.
- Don't assume a property's internal name from its label.
- Don't pull conversation message bodies here. Use `conversation-search` for that.
