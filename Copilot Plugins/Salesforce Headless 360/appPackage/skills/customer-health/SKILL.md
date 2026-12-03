---
name: customer-health
description: Assess customer health from Salesforce account, renewal, case, task, and health data plus email, calendar, documents, and Slack/Teams, scoped to what was asked: the verdict, what is driving it, or a business-review kit. Use to judge risk, explain engagement or value trends, or prepare a business review; prospect meeting prep: call-prep.
---

# Customer Health

## When to use this skill

- Asked to judge account risk/health, explain what's driving engagement or value trends, or prepare a business-review kit.
- For a prospect's pre-meeting brief instead of an existing customer, use call-prep.

## How to do it

1. Call `discover` for Account, renewal, Case, Task, and health-signal operations.
2. Call `dispatch_readonly` to pull the account's health, renewal, case, and activity data.
3. Pull supporting email, calendar, documents, or Slack/Teams context if available.
4. Scope the answer: verdict only, drivers, or a full business-review kit, as requested.

## What to watch for

- Objects: Account, Case, Task.
- Read-only.
- For renewal-date scanning specifically, see renewal-radar.
