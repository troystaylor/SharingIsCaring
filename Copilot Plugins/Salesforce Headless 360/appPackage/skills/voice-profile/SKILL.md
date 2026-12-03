---
name: voice-profile
description: Build a reusable voice profile from recent sent emails and Slack/Teams messages, scoped to what was asked: the full profile of greetings, sign-offs, length, structure, tone and recurring phrases, one trait, or referenced messages. Use during setup or when outreach drafts should sound more like the user; requires access to sent mail (Slack/Teams is optional). Available Microsoft providers may supply these existing sources, such as Outlook sent mail.
---

# Voice Profile

## When to use this skill

- During setup, or when outreach drafts should sound more like the user.
- Requires access to sent mail; Slack/Teams is optional.

## How to do it

1. Pull recent sent emails (and Slack/Teams messages if available) via the Microsoft providers.
2. Extract greetings, sign-offs, length, structure, tone, and recurring phrases.
3. Scope to what was asked: the full profile, one trait, or the referenced messages.

## What to watch for

- Requires Outlook sent-mail access; Slack/Teams optional.
- No Salesforce write. Feeds other skills like draft-outreach.
