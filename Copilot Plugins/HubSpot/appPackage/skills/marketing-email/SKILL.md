---
name: marketing-email
description: Review HubSpot marketing email performance and deliverability, and draft or edit email drafts through the MCP connector - send statistics, email health by MX group, per-contact delivery and engagement, templates, subscription types, from addresses, A/B variants and previews. Use when someone asks how emails performed, why mail is bouncing, or wants a draft created or changed.
---

# Marketing email

Apply `hubspot-access` first. Drafting also follows `hubspot-write-safety`.

## Analytics (`get_marketing_email_analytics`)

The tool has three modes. Pick the one that matches the question, and always pass a date range based on when emails were sent.

| Question | Mode |
| --- | --- |
| How did our emails do overall? Sends, deliveries, opens, clicks, bounces, unsubscribes | Account-level aggregate statistics |
| Why are emails bouncing or being deferred? Which mailbox providers have trouble? | Account email health by MX group |
| Did this contact get and open this email? | Per-contact delivery and engagement for one send |

Report rates with their base, for example "clicks 2.1% of delivered". Compare to the previous period of the same length when the user asks about change. Open counts include automated opens, so say so before using opens as a measure of interest.

## Drafts (`manage_marketing_email`)

The tool can list templates, subscription types and from addresses, create, update and clone drafts, read, edit and preview content, and manage A/B variants.

1. **Gather inputs.** Purpose, audience (a segment from `query_segments`), subject line, from address, subscription type, template and body. List the valid templates, subscription types and from addresses from the tool. Don't invent them.
2. **Draft.** Show the subject, preview text and body in full. Offer one alternate subject line for an A/B variant when it fits.
3. **Confirm.** Creating or updating a draft needs an explicit yes. Say that the connector creates drafts only. It doesn't send or schedule.
4. **Create and preview.** Make one call, then fetch the preview and show what came back.
5. **Hand off.** Tell the user to review, test and send in HubSpot.

If a write fails with a permission message, the connector may not have the email content scope. Tell the user to reconnect and grant it, or ask a HubSpot Super Admin.

## Don't

- Don't claim an email was sent. Say it was saved as a draft.
- Don't send test emails or change a live email's content unless the user asked for that exact email.
