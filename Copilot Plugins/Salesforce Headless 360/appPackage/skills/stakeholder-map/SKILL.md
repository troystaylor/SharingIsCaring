---
name: stakeholder-map
description: Build a stakeholder map from Salesforce contacts and roles plus email, calendar, calls and Slack/Teams, showing influence, stance, gaps and access paths. Use to identify decision makers, assess single-threading or plan introductions. Account brief: account-context.
---

# Stakeholder Map

## When to use this skill

- Identifying decision makers, assessing single-threading risk, or planning introductions.
- For a general account overview instead, use account-context.

## How to do it

1. Call `discover` for Contact and role operations for the account.
2. Call `dispatch_readonly` to pull contacts and roles.
3. Layer in email, calendar, call, and Slack/Teams signals to assess influence and stance.
4. Present the map: influence, stance, gaps, and access paths.

## What to watch for

- Object: Contact.
- Read-only.
