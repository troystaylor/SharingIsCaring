---
name: customer-health-analysis
description: Analyze a customer's Gainsight CS health - overall score, each scorecard measure, direction and 12-week history - and explain what is driving a change. Use when someone asks why an account's health changed, which measures are dragging the score down, or wants a health trend for one or several accounts.
---

# Customer health analysis

Apply `gainsight-access` first. This skill only reads.

## Steps

1. Resolve the company or relationship with Resolve Customer. For several accounts, scope with Get Portfolio Filters or a Run Query result, and analyze at most 10 at a time.
2. Call Ask Scorecard for each account. Keep the overall score, every measure with its value and weight if returned, the trend, and the 12-week history. Scorecards may be configured per account type, so use the measure names exactly as returned and don't assume a standard set.
3. Find the drivers:
   - Compare each measure now with its earlier values and list the ones that moved most, in either direction.
   - Note measures that have no value or haven't been updated. Say these are missing rather than treating them as zero.
   - If the overall score moved but no measure did, say the data doesn't show why.
4. Add context only from records: Fetch CTA List for open risk CTAs and Fetch Timeline Activity List (last 60 days) for events near the change. Present these as possible context and not as the cause.
5. Present:

| Section | Content |
|---|---|
| Summary | Score now, change over the period, direction |
| Measures | Table of measure, current value, earlier value, change |
| Drivers | The 2 or 3 measures that explain most of the movement |
| Data gaps | Measures missing or stale |
| Related records | Open risk CTAs and recent events, labeled as context |

## Rules

- Quote scores and dates as returned. Don't recompute a score, and don't invent a threshold for "healthy" or "at risk". Use the scorecard's own labels or colors if the tool returns them.
- History beyond 12 weeks isn't available from this tool. Say so when the user asks for a longer trend.
- Offer `customer-risk-assessment` for a broader risk view and `cta-management` to act. Don't write from this skill.
