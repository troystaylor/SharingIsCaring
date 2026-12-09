---
name: gainsight-write-safety
description: Rules for changing anything in Gainsight CS through the connector - preview the change, get explicit confirmation, check for duplicates, write once, and report exactly what changed. Use before creating or updating a CTA, CTA task, Success Plan or Timeline activity.
---

# Gainsight write safety

Gainsight writes act as the signed-in user and appear in their name on the customer record. They can't be undone from here, because the connector has no delete. Follow these rules for every change.

## Before writing

1. **Check access.** Apply `gainsight-access` first. Confirm the matching write tool is in the tool list: Manage Cockpit Actions, Manage Success Plan Actions, Create Timeline Activity or Update Timeline Activity. If it isn't, stop and say so.
2. **Resolve everything.** Use the GSID from Resolve Customer for the company or relationship and from Resolve User for owners and assignees. Use picklist values from Get Picklist Values and field names from Get Object Metadata.
3. **Preview.** Show the target (company or relationship, and the record being updated), each field and its new value, and for updates the current value beside the new one. Show note and subject text in full.
4. **Confirm.** Ask for an explicit yes for this exact change. A request to "draft", "suggest" or "look at" something isn't approval to write it. Confirm a batch as a list and cap a batch at 10 records per approval.
5. **Check for duplicates.** Before creating a CTA, Success Plan or Timeline activity, look for an existing open one with the same type and subject on the same company. If one exists, show it and ask whether to update it instead.

## Writing

- Make one write call per approved record. Don't retry a failed write blindly.
- Set only the fields the user asked for. Don't change owner, status, priority, due date or stage on your own.
- Use ISO dates, and when the user says "next Friday" or "end of the quarter", show the exact date you resolved it to in the preview.
- Never put credentials, personal data copied from other systems, or information the user marked confidential into notes or subjects.
- Timeline activities can be created or updated at company, relationship, Success Plan and CTA level, but not at scorecard level.

## After writing

- Re-read the record with the matching read tool (Fetch CTA List, Fetch Success Plan List or Fetch Timeline Activity List) and confirm the change is present.
- Report each record with its name, ID, link if returned, and what changed. If a write fails, say which fields were not saved.
- If the user says a write was wrong, offer a correcting update and show it as a new preview. Don't try to delete.
