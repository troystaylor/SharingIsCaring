---
name: aeo-visibility
description: Track how AI search engines mention your brand using HubSpot AEO through the MCP connector - share of voice, competitor comparison, tracked prompt performance, full AI engine responses, and brand recommendations, plus confirmed new tracked prompts and recommendation status updates. Use when someone asks about visibility in ChatGPT, Gemini, Perplexity or Claude answers. Needs Marketing Hub Professional or Enterprise.
---

# AEO visibility

Apply `hubspot-access` first. Writes also follow `hubspot-write-safety`. AEO needs a Marketing Hub Professional or Enterprise subscription. If a tool returns an access or subscription error, say so and stop.

## Tools

| Need | Tool |
| --- | --- |
| Brand-level metrics, share of voice, prompt performance trends, competitor comparison | `get_aeo_metrics` |
| Tracked prompts, their performance, and full AI engine response text | `manage_aeo_prompts` |
| AI-search brand recommendations and their status | `manage_aeo_recommendations` |

## Report

1. Start with `get_aeo_metrics` for the period and brand. Show share of voice for your brand and the main competitors, and the trend against the previous period of equal length.
2. List the tracked prompts that moved most, up or down, with the metric.
3. For a prompt the user cares about, read the full response text for each engine. Quote only short excerpts, and note which engine said what. Responses vary between runs, so call a single response one sample.
4. List open recommendations. Group them by theme and say which tracked prompts they relate to.

## Write

- **New tracked prompt**: show the exact prompt text, check that a similar one isn't already tracked, get an explicit yes, then create it.
- **Recommendation status**: moving a recommendation to in progress, completed or dismissed needs an explicit yes for each. Starting a content-generation action isn't done through the connector. It hands the user to HubSpot AEO, so tell them to finish it there.

## Don't

- Don't present one engine response as what the engine always says.
- Don't dismiss a recommendation on the user's behalf without being asked.
