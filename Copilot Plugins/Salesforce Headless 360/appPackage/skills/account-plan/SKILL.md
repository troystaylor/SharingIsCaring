---
name: account-plan
description: Build or retrieve an account plan from Salesforce Account, AccountPlan, pipeline, activity, and relationship data, covering vision, priorities, competition, KPIs, and relationship risks. Use to review an existing plan or create one for a customer account.
---

# Account Plan

## When to use this skill

- Asked to review an existing account plan.
- Asked to build or create an account plan for a customer account.

## How to do it

1. Call `discover` for Account, AccountPlan, pipeline (Opportunity), activity, and relationship (Contact) operations for the named account.
2. Call `describe` to confirm the AccountPlan object's fields: vision, priorities, competition, KPIs, relationship risks.
3. Call `dispatch_readonly` to retrieve the existing AccountPlan if one exists, plus supporting pipeline, activity, and relationship data.
4. If none exists and the user wants one created, draft the plan content from the gathered data and present it for review.
5. Only after explicit confirmation, call `dispatch` to create or update the AccountPlan record with the agreed content.

## What to watch for

- Objects: Account, AccountPlan, Opportunity, Contact.
- Confirm before writing. This can create or change an AccountPlan record.
- Covers vision, priorities, competition, KPIs, and relationship risks. Don't omit a section the user asked about.
