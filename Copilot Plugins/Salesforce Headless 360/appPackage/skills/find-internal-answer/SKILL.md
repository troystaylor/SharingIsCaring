---
name: find-internal-answer
description: Find a concise answer with authoritative sources from internal documents, Slack/Teams, email and Salesforce, prioritizing the newest canonical material. Use when locating a policy, approver, deck, security asset, prior precedent or teammate with relevant experience.
---

# Find Internal Answer

## When to use this skill

- Locating a policy, approver, deck, security asset, prior precedent, or a colleague with relevant experience.

## How to do it

1. Call `discover` for Salesforce knowledge or record operations relevant to the question, if applicable.
2. Pull from internal documents, Slack/Teams, and email as available, prioritizing the newest canonical material.
3. Call `dispatch_readonly` only if the answer requires a specific Salesforce record or field.
4. Give a concise answer with sources cited.

## What to watch for

- Read-only.
- Prefer the newest canonical source when documents conflict.
