---
name: cta-management
description: Find, create and update Calls to Action (CTAs) and their tasks in Gainsight Cockpit - list open, overdue or risk CTAs, open a new CTA for an account, add tasks, or change status, owner, priority and due date. Use when someone asks what CTAs are due, wants to flag a risk or opportunity on an account, or wants to update a CTA.
---

# CTA management

Apply `gainsight-access` first. Apply `gainsight-write-safety` before creating or updating anything.

## Find CTAs

1. Resolve the company with Resolve Customer, and the owner with Resolve User when the user names one. For "my CTAs", use Get Portfolio Filters or the signed-in user.
2. Call Fetch CTA List with filters for company, owner, status, type, priority and due date as needed. Learn the real field names from Get Object Metadata, and the allowed type, status and priority values from Get Picklist Values.
3. Show each CTA with name, company, type, priority, status, owner and due date. Put overdue items first and mark them. Page with Get Records when there are more.

Typical asks: "Which CTAs are due this week?", "Show all open risk CTAs for me", "What's open on Acme?".

## Create a CTA

1. Collect what's missing: company, CTA type, reason or name, priority, owner and due date. Take owner and due date from the user. Don't invent them.
2. Check for an open CTA of the same type on the same company and offer to update it instead.
3. Preview and confirm per `gainsight-write-safety`, then call Manage Cockpit Actions to create it. Add tasks in the same step only if the user listed them.

## Update a CTA or its tasks

1. Find the CTA with Fetch CTA List and show its current values.
2. Preview each changed field next to the current value, confirm, then call Manage Cockpit Actions.
3. To add a task, give its subject, owner and due date. To close a CTA, confirm the status value from Get Picklist Values first.

After any write, re-read the CTA with Fetch CTA List and report what changed.
