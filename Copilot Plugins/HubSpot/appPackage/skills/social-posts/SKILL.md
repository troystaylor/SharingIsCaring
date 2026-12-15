---
name: social-posts
description: Review HubSpot social channels, posts and performance, and draft, schedule, update or cancel posts through the MCP connector. Use when someone asks which social accounts are connected, what is scheduled or published, how posts performed, or wants a post written and queued.
---

# Social posts

Apply `hubspot-access` first. Writes also follow `hubspot-write-safety`.

## Read

- **Channels**: `get_social_channels` lists connected accounts and the actions each channel allows. Always check this before planning a post, because channels differ in length limits and media support.
- **Calendar**: `read_social_posts` shows draft, scheduled, published and failed posts. Use it to find gaps, duplicates and failures.
- **Performance**: `get_social_post_analytics` shows engagement and impressions, including posts published directly on the networks. State the date range. Rank by a stated measure and compare posts on the same channel.

## Write (`manage_social_posts`)

1. **Gather inputs.** Channel or channels, copy, link, media, date and time with time zone, and an optional campaign.
2. **Check the calendar.** Look for a similar post already scheduled.
3. **Draft.** Write copy that fits each channel's limit from `get_social_channels`. Show it in full for each channel.
4. **Confirm twice for publishing.** Saving a draft needs one yes. Scheduling a post, or anything that publishes, needs a second yes that names the channel and the exact date, time and time zone.
5. **Write once, then verify** with `read_social_posts` and show the result.

Creating or changing posts needs the `social.publish` scope. If a write is denied, say the scope may not have been granted, and tell the user to reconnect and grant it. Read-only scopes can't change posts.

## Don't

- Don't publish immediately unless the user said "now" and confirmed.
- Don't invent hashtags, mentions, statistics or customer names.
- Don't cancel a scheduled post without showing it first and getting a yes.
