---
name: segment-management
description: Find, inspect, build and maintain HubSpot segments (lists) through the MCP connector - search segments, preview how many records match a filter, list members, create static or dynamic segments, convert between them, add or remove members, manage exclusions, and delete or restore. Use when someone asks about a list or audience, or wants to build one.
---

# Segment management

Apply `hubspot-access` first. Writes also follow `hubspot-write-safety`. Reads use `query_segments`. Writes use `manage_segment`.

## Read

- **Find**: search segments by name with `query_segments`. Deleted segments are searchable, so say when a match is deleted.
- **Inspect**: fetch a segment's definition and where it's used, such as in emails or workflows. Use this before any change.
- **Members**: list the records in a segment, with a page cap you state.
- **Preview**: before creating a dynamic segment, preview how many records a filter matches. Show the count and a sample of three or four records so the user can sanity-check it.

## Write

1. **Pick the type.** Static segments hold a fixed set of records. Dynamic segments update as records change. If the user isn't sure, explain the difference in one line and recommend one.
2. **Build the filter.** Use property names from `search_properties` and values from `get_properties`. Never guess.
3. **Preview and confirm.** Show the name, object type, type, filter and the preview count. Each write needs its own explicit yes, as the tool also requires.
4. **Membership changes.** For a static segment, add or remove records by ID after showing the list. Cap at 10 records per approval unless the user confirms a larger list explicitly.
5. **Convert, delete, restore, exclusions.** These are higher-risk. Before any of them, inspect where the segment is used and tell the user which emails or workflows depend on it. Deleting or converting a segment used by a sent or scheduled email can change who receives it.
6. **Verify.** Re-read the segment and report its type, filter and member count.

## Don't

- Don't create a segment with no filter or a filter that matches the whole database.
- Don't delete a segment because it looks unused. Check usage first.
