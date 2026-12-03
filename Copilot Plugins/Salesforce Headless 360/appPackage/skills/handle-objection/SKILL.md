---
name: handle-objection
description: Build a grounded response to a customer objection from the current deal, win-loss history, customer evidence and approved internal documents, scoped to what was asked: what is really being said, the ways to respond, or the proof points to use. Use when interpreting pricing, timing, trust or competitive pushback and preparing a talk track or written reply.
---

# Handle Objection

## When to use this skill

- Interpreting pricing, timing, trust, or competitive pushback and preparing a talk track or written reply.

## How to do it

1. Call `discover` for the current deal's Opportunity data and prior win-loss history.
2. Call `dispatch_readonly` to pull deal context and win-loss history.
3. Combine with customer evidence and any approved internal documents.
4. Scope to what was asked: interpreting the objection, response options, or proof points.

## What to watch for

- Object: Opportunity.
- Read-only. Produces a reply or talk track, not a CRM change.
- Only use approved internal documents as proof points.
