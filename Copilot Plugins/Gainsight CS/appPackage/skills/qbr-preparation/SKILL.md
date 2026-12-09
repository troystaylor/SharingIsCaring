---
name: qbr-preparation
description: Aggregate health, milestones, risks and account activity from Gainsight CS into the data and storyline for a quarterly or executive business review (QBR or EBR) - health trend, Success Plan outcomes, wins on the Timeline, open risks, stakeholder changes and next-period goals. Use when someone is preparing a customer business review, a QBR deck or a value summary for an account.
---

# QBR preparation

Apply `gainsight-access` first. This skill only reads. Its output is a draft for the user to put into a document or deck.

## Steps

1. Resolve the company with Resolve Customer. Ask for the review period, and default to the last 90 days if the user doesn't say. State the dates.
2. Gather for that period:
   - Ask Scorecard: current score, measures, and the 12-week trend. Note that history longer than 12 weeks isn't available from this tool.
   - Fetch Success Plan List: objectives with status, owners and dates, including those completed in the period.
   - Fetch Timeline Activity List: meetings, milestones and updates in the period. Look for wins, launches, escalations and executive contact.
   - Fetch CTA List: risk and opportunity CTAs opened and closed in the period, and those still open.
   - Fetch Customer Contacts: current stakeholders and roles.
   - Run Query on Company for ARR and renewal date when the user wants commercial context. Learn field names with Get Object Metadata.
   - Ask Staircase, if available, for sentiment and communication themes.
3. Draft the storyline:

| Section | Content |
|---|---|
| Where we started | Goals and objectives for the period |
| What we delivered | Objectives completed and wins, each with its date and source |
| Health | Score movement and the measures behind it |
| Risks and how we handled them | Closed and open risk CTAs |
| People | Stakeholders and any changes, as far as the records show |
| Next period | Proposed goals, each tied to an open objective, risk or opportunity |
| Open questions | Missing data the user should fill in |

## Rules

- Use only what the records show. Don't claim ROI, savings or adoption numbers unless a Gainsight field or note contains them, and quote that source.
- Mark any customer-facing claim that rests on a single Timeline note.
- Don't write to Gainsight. Offer `timeline-logging` to log the review and `cta-management` for the next-period actions after the meeting.
