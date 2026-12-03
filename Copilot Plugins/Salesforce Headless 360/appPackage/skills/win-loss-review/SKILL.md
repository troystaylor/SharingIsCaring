---
name: win-loss-review
description: Build a win-loss analysis from closed Salesforce opportunities, stage history, call transcripts and email, showing win rates, loss stages, objections and deal patterns. Use to explain wins and losses, compare segments or identify coaching and process changes.
---

# Win Loss Review

## When to use this skill

- Explaining wins and losses, comparing segments, or identifying coaching and process changes.

## How to do it

1. Call `discover` for closed Opportunity and stage-history operations.
2. Call `dispatch_readonly` to pull closed opportunities, stage history, and related transcripts/email.
3. Compute win rates, loss stages, and objection patterns, and present the analysis.

## What to watch for

- Object: Opportunity (closed).
- Read-only.
