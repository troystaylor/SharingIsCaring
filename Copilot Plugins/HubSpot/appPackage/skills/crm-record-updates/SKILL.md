---
name: crm-record-updates
description: Create and update HubSpot CRM records, log calls, meetings, notes, emails and tasks, and associate records through the MCP connector, always after a preview and explicit confirmation. Use when someone asks to add a contact, update a deal stage, log a call, create a follow-up task, add a note or link two records.
---

# CRM record updates

Apply `hubspot-access` and `hubspot-write-safety` first. This skill uses `manage_crm_objects`.

## Steps

1. **Understand the change.** Restate what the user wants in one line: object, record, fields, values.
2. **Check write access.** Call `discover_hubspot_schema`. Users can't write every type. Revenue objects such as quotes and invoices, and users, are read-only for most connectors.
3. **Find the target.** Search for the record with `search_crm_objects`. For creates, search for a duplicate first.
4. **Resolve values.** Get internal property names with `search_properties` and allowed enumeration values with `get_properties` for the specific property. Get owner IDs from `search_owners`. Get pipeline and stage IDs from `discover_hubspot_schema`. A pipeline stage can have required properties, so expect a rejected write if one is missing and report the message.
5. **Associations.** Call `tool_guidance` for `manage_crm_objects` before any association or association label operation. Confirm both records exist and the label is valid.
6. **Preview and confirm.** Show the proposed change as a table, as `hubspot-write-safety` describes. The tool also shows a proposed-changes summary and needs confirmation, so wait for the user's yes before calling it.
7. **Write and verify.** Make one call, then re-read the record and show the result.

## Activities

- **Note**: body text and the record it belongs to.
- **Task**: title, due date, owner and the associated record. Use the user's time zone for due dates and state it.
- **Call or meeting**: date and time, duration, outcome, notes and attendees if known. Log only what the user told you. Don't infer outcomes.
- **Email**: logs an email on a record. It doesn't send mail. To send marketing email, use `marketing-email`.

## Don't

- Don't update many records on one approval beyond the batch cap in `hubspot-write-safety`.
- Don't delete records. Say the connector doesn't delete and point the user to HubSpot.
- Don't write a value you had to guess. Ask.
