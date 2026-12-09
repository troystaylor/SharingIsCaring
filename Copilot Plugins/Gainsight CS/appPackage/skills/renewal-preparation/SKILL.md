---
name: renewal-preparation
description: Prepare for an upcoming renewal in Gainsight CS - contract and ARR context, health trend, open risks, Success Plan progress, engagement history and stakeholders, with a short renewal-readiness assessment. Use when someone asks to prep a renewal, review renewals coming up this quarter, or check whether an account is ready to renew.
---

# Renewal preparation

Apply `gainsight-access` first. This skill reads, and may hand off to `cta-management` or `timeline-logging` for follow-up writes.

## One account

1. Resolve the company with Resolve Customer.
2. Use Get Object Metadata on the Company (and Relationship, if used) to find the real fields for ARR, renewal date, contract dates, stage and CSM. Read them with Run Query.
3. Gather:
   - Ask Scorecard: current score, measures and 12-week trend.
   - Fetch CTA List: open and recent closed CTAs, especially risk and renewal types.
   - Fetch Success Plan List: objectives, owners, due dates and status.
   - Fetch Timeline Activity List: last 6 months, noting the most recent executive or sponsor contact.
   - Fetch Customer Contacts: decision makers, champions and anyone with a missing or old contact.
   - Ask Staircase, if available.
4. Write the brief:

| Section | Content |
|---|---|
| Renewal snapshot | Renewal date, ARR, CSM, stage |
| Readiness | Ready, At risk or Unclear, with the 2 or 3 facts that led you there |
| Risks | Open risk CTAs and falling measures |
| Value delivered | Completed Success Plan objectives and wins logged on Timeline |
| Stakeholders | Contacts, roles, and the last interaction with each when found |
| Gaps | What you couldn't find, for example no activity in 60 days or no sponsor contact |
| Next steps | Up to 5, each with a suggested owner and date |

## Several accounts

For "renewals this quarter", use Get Portfolio Filters plus Run Query on renewal date, rank by ARR, and show one row per account with renewal date, health and open risk count. Offer to run the single-account brief for any of them.

## Rules

- Readiness is a judgment from the records. Say it is one, show the evidence, and never present it as a prediction or forecast.
- If the renewal date or ARR field isn't populated, say so and don't estimate.
