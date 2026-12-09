---
name: engagement-gap-scan
description: Find Gainsight CS accounts with no recent customer engagement on the Timeline - no meeting, call or email logged in a set number of days - ranked by ARR and health. Use when someone asks which accounts have gone quiet, haven't been contacted lately, or need a touch.
---

# Engagement gap scan

Apply `gainsight-access` first. This skill reads, and may hand off to `cta-management` or `timeline-logging`.

## Steps

1. **Scope.** Call Get Portfolio Filters for the user's book of business. Use another CSM's portfolio only if the user names them, resolved with Resolve User.
2. **Threshold.** Use the number of days the user gives. Default to 30 for customers and 60 for low-ARR accounts, and say what you used. Ask which activity types count if the user cares, for example meetings only. Learn the types with Get Activity Types Config.
3. **Companies.** Run Query on Company for portfolio accounts with name, ARR, renewal date and health. Learn field names with Get Object Metadata. Page with Get Records.
4. **Last contact.** Use Run Query on Timeline activities to get the most recent qualifying activity per company in the window, or Fetch Timeline Activity List per company for a short list. Prefer one query over one call per account. An account with no qualifying activity in the window is a gap. Say "none in N days", and if the Timeline has nothing at all, say that instead of claiming a date.
5. **Rank.** Sort gaps by renewal proximity, then ARR, then health. For up to 10 top gaps, call Ask Scorecard for the current score.
6. **Present.**

| Column | Content |
|---|---|
| Account | Name and ARR |
| Last engagement | Date and type, or "none in N days" |
| Days quiet | Count since the last qualifying activity |
| Health | Score and trend |
| Renewal | Date |

## Rules

- Internal notes and system-generated activity may not be customer contact. If the activity types are unclear, ask which ones to count.
- Offer to create a CTA for each top gap through `cta-management`, or to log a touch through `timeline-logging`. Don't write from this skill.
