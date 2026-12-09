---
name: staircase-insights
description: Pull qualitative account insight from Staircase AI through Gainsight CS - sentiment, risks and communication summaries - and combine it with health and activity data. Use when someone asks how a customer feels, what the sentiment is, what Staircase says about an account, or wants a qualitative read to go with the health score. Works only for tenants that use both Gainsight CS and Staircase AI.
---

# Staircase insights

Apply `gainsight-access` first. This skill only reads.

## Check availability first

Look for Ask Staircase in the tool list. If it isn't there, say that Staircase insights need a tenant with both Gainsight CS and Staircase AI, or that your Gainsight admin has the tool turned off, and offer `account-briefing` for a data-only view. Don't try to substitute other tools to guess sentiment.

## Steps

1. Resolve the company with Resolve Customer.
2. Call Ask Staircase with a specific question, such as current sentiment, risks, or a summary of recent communication. Ask separate questions rather than one broad one when the user wants more than one thing.
3. Call Ask Scorecard and Fetch Timeline Activity List (last 60 days) so the qualitative view sits next to the numbers.
4. Present:

| Section | Content |
|---|---|
| Sentiment | What Staircase reports, in its words |
| Risks and themes | Each item Staircase returned |
| Health | Score and trend from the scorecard |
| Logged activity | Recent Timeline entries |
| Where they agree or differ | Cases where sentiment and health point in different directions |

## Rules

- Attribute every qualitative statement to Staircase. Don't present it as a Gainsight score or as your own judgment.
- If Staircase and the scorecard disagree, show both. Don't average them or choose one.
- If Staircase returns little for the account, say it has limited data rather than filling the gap.
- Offer `cta-management` if the insight points to a risk. Don't create anything from this skill.
