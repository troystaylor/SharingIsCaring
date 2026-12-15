---
name: content-analytics
description: Report on HubSpot content performance through the MCP connector - views, submissions and conversion rates for landing pages, website pages and blog posts, as totals, time series, summaries and viewer lookups. Use when someone asks which pages or posts perform best, how a page's traffic changed, or who viewed a page.
---

# Content analytics

Apply `hubspot-access` first. This skill uses `get_content_analytics_report`, which covers landing pages, website pages and blog posts. It is read-only.

## Steps

1. **Scope.** Confirm the content type, the pages or posts (or all), the metric and the date range. Default to the last 30 days and say so.
2. **Pick the shape.** Totals for one number, a time series for a trend, a summary aggregate for a ranking, and a viewer lookup to see who viewed a page. If the tool's parameters are unclear, call `tool_guidance`.
3. **Run and check.** Look at the result for gaps, such as pages with no data in the period, before interpreting.
4. **Compare fairly.** For change over time, use a previous period of equal length. For rankings, state the measure, such as conversion rate versus raw views, and warn when a high rate sits on a small number of views.

## Output

- A table: content, views, submissions, conversion rate, and the date range.
- Three findings at most, each with its number.
- One suggested action per finding, such as updating a high-traffic, low-conversion page.
- Sources: content IDs and titles.

## Viewer lookups

A viewer lookup returns people who viewed content. Use it only for the content the user named, don't expand it to a general list of people, and treat the result as personal data. Don't copy it into another system without the user asking.

## Don't

- Don't report conversion without saying whether it is submissions per view.
- Don't tie a change in traffic to a cause you can't see in the data.
