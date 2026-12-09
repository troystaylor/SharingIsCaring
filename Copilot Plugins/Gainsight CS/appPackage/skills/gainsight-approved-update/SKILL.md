---
name: gainsight-approved-update
description: Make a change in Gainsight CS only after the user approves the exact change - route the request to the right write tool for CTAs, CTA tasks, Success Plans or Timeline activities, show a preview, get approval, write, and verify. Use when someone asks to create or update a Gainsight record and the record type isn't already named by a more specific skill, or asks to make a change "with approval".
---

# Gainsight approved update

Apply `gainsight-access` first and follow `gainsight-write-safety` for the whole flow. This skill is the entry point for any write request.

## Supported records

| Record | Write tool | More detail |
|---|---|---|
| CTA and CTA tasks | Manage Cockpit Actions | `cta-management` |
| Success Plan, objectives | Manage Success Plan Actions | `success-plan-management` |
| Timeline activity (create) | Create Timeline Activity | `timeline-logging` |
| Timeline activity (update) | Update Timeline Activity | `timeline-logging` |

Anything else, such as company fields, scorecards, deleting records or admin configuration, isn't supported by the connector. Say so, and point the user to Gainsight.

## Steps

1. **Classify the request.** Decide the record type and whether it is a create or an update. If it is unclear, ask one short question. Use the more specific skill when the type is clear, and keep following this flow.
2. **Check the tool exists.** If the write tool is missing from the tool list, stop and explain that your Gainsight admin has it off or the connection is read-only.
3. **Resolve and validate.** Use Resolve Customer, Resolve User, Get Object Metadata and Get Picklist Values so every field name and value is real. Don't proceed with a guessed value.
4. **Preview.** Show a table of the target record, each field, its current value (for updates) and its new value. Show the full text of notes and subjects.
5. **Get approval.** Ask for a clear yes for this exact change. Treat edits as a new preview. Without approval, stop and write nothing.
6. **Write once.** Make one call per approved record. Report a failure with the fields that weren't saved, and don't retry blindly.
7. **Verify.** Re-read the record with the matching read tool, and report its name, ID, link and the fields that changed.

## Rules

- The approval covers only what was previewed. A later change needs a new preview.
- Don't use this skill to apply a bulk change to more than 10 records at once. Split it into batches and approve each.
- Keep a short summary of what changed in your reply so the user has a record of it.
