---
name: portfolio-health-review
description: Review the health of the signed-in user's book of business in Gainsight CS - which accounts are red or declining, who has overdue CTAs, and where to focus this week. Use when a CSM or manager asks about their portfolio, at-risk accounts, accounts with falling health, or what needs attention across their customers.
---

# Portfolio health review

Apply `gainsight-access` first. This skill only reads.

## Steps

1. **Scope.** Call Get Portfolio Filters to get the user's portfolio conditions, and use them in every query so results cover only their book of business. If the user names a different CSM or team, resolve them with Resolve User and say you are looking at that person's accounts, not theirs. If the filters are unavailable, ask the user how to scope the review.
2. **Pull accounts.** Use Run Query on the Company object with the portfolio filters. Learn field names first with Get Object Metadata. Ask for name, ARR, renewal date, CSM and the overall health field. Page with Get Records until you have the whole portfolio or reach a cap you state.
3. **Rank by risk.** Pick the accounts that are red, or have a health score that dropped, or renew within the window the user gave (default 90 days). For up to 10 of the highest-ARR accounts in that set, call Ask Scorecard for measures and trend.
4. **Open work.** Fetch CTA List for the portfolio, filtered to open risk CTAs and to CTAs past their due date. Group by company.
5. **Present.**

| Column | Content |
|---|---|
| Account | Name and ARR |
| Health | Current score and change |
| Why | The measures driving it |
| Open risk CTAs | Count and oldest due date |
| Renewal | Date |

End with the top 3 actions for the week, each tied to an account and a record above.

## Rules

- State the scope at the top: whose portfolio, how many accounts, and the date the data was read.
- Don't call an account at risk from one measure alone. Say which measures led you there.
- Offer `renewal-preparation` for any renewing account and `cta-management` to create missing CTAs. Don't write anything from this skill.
