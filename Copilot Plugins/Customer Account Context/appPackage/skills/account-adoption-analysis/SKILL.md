---
name: account-adoption-analysis
description: Analyze how a customer account is adopting your product from usage and adoption data - which features and teams are active, trends, licensed versus active users, and where adoption is thin. Use when someone asks how an account is using the product, whether they are getting value, who isn't using it, or wants an adoption read before a business review.
---

# Account adoption analysis

This skill only reads. It has no connector of its own yet, so it uses what is available, in this order:

1. Tools from other installed plugins that return usage or adoption data for the account, for example a customer success or analytics plugin.
2. Files the user points to or attaches: exports, dashboards or reports in SharePoint, OneDrive or the chat.
3. Figures the user types in.

Say which source you used. If there is none, say that adoption data wasn't available, list what you need (see below), and stop. Don't estimate usage.

## Data you need

Licensed seats or entitlements, active users by period, usage by feature or module, usage by team or site, and the period and date of the data. Ask for what is missing before you analyze.

## Steps

1. **Identify the account and period.** Default to the last 90 days against the 90 days before, and say so.
2. **Compute from the data given:**
   - Licensed versus active users, and the share active in the period.
   - Trend: change in active users and in usage of each feature.
   - Depth: how many of the features that were bought or rolled out are in use.
   - Spread: which teams, sites or roles use the product and which don't.
3. **Read it:**

| Section | Content |
|---|---|
| Summary | One sentence on adoption and direction |
| Numbers | Table: measure, this period, previous period, change |
| Strong areas | Features and teams with healthy, growing usage |
| Thin areas | Licensed but unused features, inactive teams, falling usage |
| Questions | What to ask the customer to explain the thin areas |
| Data notes | Source, date, gaps and anything that doesn't add up |

## Rules

- Only calculate from numbers you were given. Show the formula for any rate you compute.
- Don't call usage "good" or "bad" without a benchmark from the user or the data. Compare the account with its own past and with its licensed seats.
- If sources disagree, show both.
- Offer `training-gap-analysis` for thin areas that may be about skills, and `account-context-brief` for the full picture.
