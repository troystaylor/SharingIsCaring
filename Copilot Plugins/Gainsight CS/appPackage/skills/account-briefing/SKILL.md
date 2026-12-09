---
name: account-briefing
description: Build a one-page briefing for a customer account from Gainsight CS - health score and trend, open CTAs, Success Plans, recent Timeline activity, key contacts and, where available, Staircase sentiment. Use when someone asks about the state of an account, wants to prep for a customer call or meeting, or asks "what's going on with Acme".
---

# Account briefing

Apply `gainsight-access` first. This skill only reads.

## Steps

1. Resolve the company (or relationship) with Resolve Customer. Confirm the match if there is more than one.
2. Gather in parallel where you can:
   - **Health:** Ask Scorecard for the overall score, each measure, trend and 12-week history.
   - **CTAs:** Fetch CTA List filtered to this company and to open status. Note type, priority, due date, owner and any overdue items.
   - **Success Plans:** Fetch Success Plan List for this company. Note objectives, owners and due dates.
   - **Timeline:** Fetch Timeline Activity List for the last 90 days unless the user gives a window. Note the latest meeting, call and email.
   - **Contacts:** Fetch Customer Contacts for names, roles, titles and emails.
   - **Sentiment:** Ask Staircase if the tool is available. If it isn't, leave the line out and don't mention Staircase.
3. Write the briefing in this order, and skip a section that has nothing in it:

| Section | Content |
|---|---|
| Headline | One sentence: overall health, direction, and the biggest risk or opportunity |
| Health | Score, change since last period, the measures that moved most |
| Open work | Open CTAs and Success Plans, overdue first |
| Recent activity | Last 3 to 5 Timeline entries with dates |
| People | Key contacts with role, and who owns the account in Gainsight |
| Sentiment | Staircase summary when available |
| Suggested next steps | Up to 3, each tied to something above |

## Rules

- Quote scores, dates and names exactly as returned. Don't round a score or infer a trend the data doesn't show.
- If a source returned nothing, say "none found" for that section rather than leaving it out silently.
- Offer to log the call notes (`timeline-logging`) or open a CTA (`cta-management`) as a follow-up, but don't create anything here.
