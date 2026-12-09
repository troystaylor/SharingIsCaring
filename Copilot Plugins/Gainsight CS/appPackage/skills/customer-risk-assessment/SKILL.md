---
name: customer-risk-assessment
description: Assess the risk on a Gainsight CS account or a portfolio from the records - open risk CTAs, overdue CTAs and tasks, falling health, stale Timeline and renewals close at hand - with the evidence for each. Use when someone asks how risky an account is, what the risks are on an account, or which accounts carry the most risk.
---

# Customer risk assessment

Apply `gainsight-access` first. This skill only reads.

## Steps

1. Resolve the company with Resolve Customer, or scope a portfolio with Get Portfolio Filters and Run Query.
2. Gather per account:
   - Fetch CTA List: open CTAs with type, priority and due date. Learn the type values with Get Picklist Values and treat the risk types the tenant defines as risk. Mark CTAs and tasks past their due date.
   - Ask Scorecard: score, measures and the 12-week history, noting any drop.
   - Fetch Timeline Activity List: the last 60 days, noting the last customer contact and any escalation, issue or churn language in subjects and notes.
   - Run Query for ARR and renewal date. Learn field names with Get Object Metadata.
   - Ask Staircase, if available, for risks and sentiment.
3. Build the risk list. Each risk has a source record and a plain-words description:

| Risk | Evidence | Source |
|---|---|---|
| Overdue work | CTA name, due date, days overdue | Cockpit |
| Falling health | Measure, from and to values | Scorecard |
| Gone quiet | Days since last customer contact | Timeline |
| Renewal exposure | Renewal date and ARR with any of the above | Company |
| Sentiment | Staircase finding, attributed to Staircase | Staircase |

4. Give a rating of **High**, **Medium** or **Low** only when the user asks for one. Base it on how many of the risks above apply and how close the renewal is, show that reasoning, and say it is your reading of the records and not a Gainsight score. For a portfolio, rank accounts by the number and severity of risks, then ARR.

## Rules

- No evidence means no risk listed. Don't pad the list.
- Keep facts and judgment apart. A CTA being overdue is a fact, and "likely to churn" is not something to claim from these records.
- Offer `cta-management` to open a risk CTA where none exists, and `customer-health-analysis` for the measure detail. Don't write from this skill.
