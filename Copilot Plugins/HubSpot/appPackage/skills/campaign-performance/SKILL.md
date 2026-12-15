---
name: campaign-performance
description: Report on and manage HubSpot marketing campaigns through the MCP connector - campaign metrics, asset performance, contacts reached, closed-won revenue attribution, and confirmed campaign creation, owner changes and asset associations. Use when someone asks how a campaign performed, which assets drove results, or wants to set up or update a campaign.
---

# Campaign performance

Apply `hubspot-access` first. Writes also follow `hubspot-write-safety`.

## Which tool

| Question | Tool |
| --- | --- |
| Engagement, asset metrics, contacts reached, any deal stage | `read_campaign_data` |
| Revenue and deals attributed, closed-won only | `get_campaign_attribution_reports` |
| Create or update a campaign, set an owner, manage assets | `manage_campaign_objects` |

Call `tool_guidance` for `read_campaign_data` and `get_campaign_attribution_reports` before first use, because both have required parameters. Attribution can run long and may need polling, so wait for the result instead of reporting a partial one.

## Report

1. **Find the campaign.** Search for it by name. If several match, list them and ask. State the date range for the analysis.
2. **Pull metrics.** Use `read_campaign_data` for engagement and asset metrics, and `get_campaign_attribution_reports` for closed-won revenue. Don't mix the two. Attribution covers closed-won deals only, so say that beside any revenue number.
3. **Compare.** Show each asset with its main metrics and rank them. If the user wants a comparison to another campaign or period, use the same date length and the same measures.
4. **Interpret.** Give two or three findings, each with its number and the data it came from, and one suggested next step. Say when a sample is small.

## Manage

1. Show the proposed campaign name, dates, owner, goal and assets to associate, with the asset type and ID of each.
2. Get an explicit yes. Then call `manage_campaign_objects` once.
3. Re-read the campaign and show the result.

Asset associations don't publish or send anything. To send email or post to social, use `marketing-email` or `social-posts`.
