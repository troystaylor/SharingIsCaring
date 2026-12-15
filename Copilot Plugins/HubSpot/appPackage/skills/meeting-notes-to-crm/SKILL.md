---
name: meeting-notes-to-crm
description: Turn meeting or call notes into HubSpot updates through the MCP connector - find the right contacts, company and deal, log the meeting or call, propose property changes and follow-up tasks, and write them all after one confirmed preview. Use when someone pastes or describes what happened in a meeting and wants HubSpot brought up to date.
---

# Meeting notes to CRM

Apply `hubspot-access` and `hubspot-write-safety` first. Writes use `manage_crm_objects`.

## Steps

1. **Extract facts.** From the notes, list: who attended (names, companies), date and duration, what was discussed, decisions, next steps with owners and dates, and any changes to the deal (stage, amount, close date, competitors, blockers). Mark anything the notes don't say as unknown. Don't infer outcomes.
2. **Match records.** Find each attendee with `search_crm_objects` by email first, then name and company. Find the company and the open deal the same way. If a match is ambiguous or missing, list the candidates and ask. Don't create a new contact until you've searched for an existing one.
3. **Resolve values.** Get property names with `search_properties`, enumeration values with `get_properties`, stage IDs from `discover_hubspot_schema` and owner IDs from `search_owners`. Use the user's time zone for dates and state it.
4. **Build one change set.** Propose, in this order:
   - A meeting (or call) record with the date, duration, title, notes summary and attendees, associated to the contact, company and deal.
   - Property updates the notes clearly support, such as next step, stage or close date. Show the current value beside each new value.
   - Follow-up tasks with title, due date, owner and associations.
   - New contacts, only for attendees with no match and only when the user wants them.
5. **Preview and confirm.** Show the whole change set as tables. Ask for one explicit yes, and let the user remove or edit items. Stage, amount and close date changes need the user's yes on those lines specifically.
6. **Write and verify.** Make the calls one at a time in the order above, stop on the first failure and report what was applied, then re-read the records and summarize.

## Don't

- Don't copy sensitive details such as health, finances or personal circumstances into notes unless the user asked.
- Don't set a deal to closed won or closed lost from notes alone. Ask.
- Don't write verbatim quotes the user didn't provide.
