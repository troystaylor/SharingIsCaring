---
name: closed-lost-analysis
description: Find patterns in why HubSpot deals are lost through the MCP connector - closed-lost counts and amounts by reason, stage, source, owner, segment and period, plus a read of activity and conversations on a sample of lost deals. Use when someone asks why deals are lost, where the pipeline leaks, or how losses compare with wins.
---

# Closed-lost analysis

Apply `hubspot-access` first. This skill is read-only and builds on `crm-reporting-sql`.

## Steps

1. **Scope.** Confirm the period, pipeline, owner or team, and minimum deal amount. Default to the last 12 months and all pipelines, and say so.
2. **Find the fields.** Call `discover_hubspot_schema` for the deal pipelines and the closed-lost stage IDs. Use `search_properties` for a lost reason, competitor, source, deal type and amount. If the account has no lost-reason property, say so, because the analysis will rely on activity text instead.
3. **Quantify.** Use `query_crm_data` (read `tool_guidance` first) to count and sum closed-lost deals by reason, by the stage they were in before loss if a property records it, by source, by owner and by month. Run the same cuts on closed-won deals for the same period so you can compare.
4. **Sample.** Pick up to 10 lost deals: the largest, plus a spread across reasons. For each, read the associated notes, emails, meetings and conversation excerpts with `search_communications` and `search_conversations`. Look for named competitors, pricing or budget objections, missing stakeholders, long silences and slow responses.
5. **Synthesize.** Group findings into themes. For each theme give the count of deals and amount, two example deals, and the evidence.

## Output

- **Headline**: how many deals, how much amount, and the win rate (won / (won + lost)) for the period, with the counts.
- **Where we lose**: tables by reason, source, owner and stage.
- **Themes from the sample**: with deal IDs and short excerpts. Say the sample size and how it was chosen.
- **What to try**: two or three actions, each tied to a theme.
- **Caveats**: missing lost reasons, small groups, mixed currencies.

## Don't

- Don't call a theme a cause. Say it is a pattern in the data.
- Don't report a rate for a group with very few deals without saying how few.
- Don't name individual reps as the reason deals are lost. Show the owner split as data and stop there.
