---
name: csm-daily-plan
description: Build a prioritized plan for today or this week from Gainsight CS - CTAs due or overdue, renewals coming up, and accounts that need a touch. Use when a CSM asks what to work on today, what is due this week, or wants a start-of-day or start-of-week plan for their book of business.
---

# CSM daily plan

Apply `gainsight-access` first. This skill only reads.

## Steps

1. **Scope.** Call Get Portfolio Filters for the signed-in user's book of business. Use the same conditions in every query below. If the user asks for another CSM, resolve them with Resolve User and say whose plan it is.
2. **Window.** Use today for "today" and the next 7 days for "this week", unless the user gives dates. State the exact dates.
3. **Gather:**
   - Fetch CTA List for open CTAs owned by the user that are overdue or due in the window. Learn field names with Get Object Metadata and status values with Get Picklist Values.
   - Run Query on Company for accounts in the portfolio that renew within 30 days after the window, with ARR and health.
   - Ask Scorecard for the accounts that appear in both lists above, and for any red accounts, up to 10 accounts.
   - Fetch Timeline Activity List for meetings the user logged in the window when the user asks what is already done.
4. **Rank.** Order by: overdue CTAs on red or renewing accounts, then other overdue CTAs, then CTAs due in the window by priority, then renewals without any open CTA. Break ties by ARR.
5. **Present.**

| Section | Content |
|---|---|
| Overdue | CTA, account, days overdue, priority |
| Due in the window | CTA, account, due date, priority |
| Renewals to watch | Account, renewal date, health, ARR, and whether a CTA is open |
| Suggested focus | The top 3 items to do first, each with the reason |

## Rules

- Show counts only from what you read, and say if you capped the page size.
- Offer `account-briefing` for any account the user wants to prep, and `cta-management` for changes. Don't write anything from this skill.
- If nothing is overdue or due, say so and offer `engagement-gap-scan`.
