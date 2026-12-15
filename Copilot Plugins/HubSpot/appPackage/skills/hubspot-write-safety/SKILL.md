---
name: hubspot-write-safety
description: Rules for changing anything in HubSpot through the MCP connector - check write access, preview the change, get explicit confirmation, write once, verify, and report exactly what changed. Use before any create, update, associate, publish, schedule, delete or restore in HubSpot, including CRM records, activities, properties, pipelines, segments, campaigns, emails, social posts and landing pages.
---

# HubSpot write safety

HubSpot changes act as the signed-in user and appear in the account's audit log. Follow these rules for every change.

## Before writing

1. **Check access.** Apply `hubspot-access` first. Call `discover_hubspot_schema` and confirm the user can write the object type. If the user can't, stop and say so.
2. **Look for duplicates.** Before creating a contact, company, deal or ticket, search for an existing record with the same email, domain, name or subject. If one exists, show it and ask whether to update it instead.
3. **Preview.** Show the target (object type and record ID or name), each property and its new value, and for updates the current value beside it. For associations show both records and the label. Show a draft email, post or page body in full.
4. **Confirm.** Ask for an explicit yes for this exact change. "Look at", "draft" or "suggest" isn't approval to write. Confirm batch changes as a list and cap a batch at 10 records per approval.
5. **Use known values.** Take property names, enumeration values, pipeline and stage IDs and owner IDs from tool output. Never invent them.

## Higher-risk changes

These need a second, separate confirmation that names the consequence:

- Publishing or scheduling anything customers or the public will see: landing pages, social posts, and any campaign or email that sends.
- Cancelling a scheduled social post.
- Deleting, restoring or converting a segment, or changing a segment's exclusions.
- Creating or changing custom properties, pipelines, custom object types, association labels, object renames or object activations. These change the account's data model for everyone.
- Changing a deal's pipeline, stage or amount, or a ticket's status, in bulk.

## Writing

- Make one write call per approved change, not a retry loop. Use the tool's own confirmation step when it has one, and still confirm with the user first.
- Don't change owner, stage, amount, close date or lifecycle stage unless the user asked for that field.
- Don't write secrets, tokens or personal data copied from another source.
- Put a short marker on anything you create when the object has a notes or description field, such as `Created with Copilot`.

## After writing

- Re-read the record with `get_crm_objects` (or the matching read tool) and confirm the change is present.
- Report each item with its type, ID, name and what changed. If a write fails, say which fields were not saved and don't retry blindly.
- If the user says a change was wrong, show a corrective edit as a new preview. Don't delete a record to undo an edit.
