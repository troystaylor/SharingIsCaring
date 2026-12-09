---
name: success-plan-management
description: Find, create and update Success Plans in Gainsight CS - list active or renewing plans, draft a plan with objectives, owners and due dates, or change a plan's owner, status or dates. Use when someone asks about the Success Plans for an account, wants to set up a plan for a goal such as go-live or adoption, or wants to update one.
---

# Success Plan management

Apply `gainsight-access` first. Apply `gainsight-write-safety` before creating or updating anything.

## Find plans

1. Resolve the company with Resolve Customer.
2. Call Fetch Success Plan List with filters for company, owner, status, type and due date. Learn the field names with Get Object Metadata and the status and type values with Get Picklist Values.
3. Show each plan with name, type, status, owner, due date and objectives. Page with Get Records when needed.

Typical asks: "Show all active Success Plans for Acme", "Which Success Plans are due for renewal this quarter?".

## Create a plan

1. Gather from the user: company, plan name or type, objective or objectives, owner and due date for each. If the user only gives a goal such as "go-live next month", propose objectives and show them as a draft for the user to edit. Don't write the draft until they approve it.
2. Resolve owners with Resolve User. Resolve relative dates to exact dates and show them.
3. Look for an existing active plan with the same goal on this company and offer to update it instead.
4. Preview and confirm per `gainsight-write-safety`, then call Manage Success Plan Actions.

## Update a plan

1. Find the plan, show its current values, and preview each change beside the current value.
2. Confirm, then call Manage Success Plan Actions. Change only what the user named. For example, changing the owner doesn't change the due date.

After any write, re-read the plan with Fetch Success Plan List and report what changed.
