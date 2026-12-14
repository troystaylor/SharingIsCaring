---
name: chart-of-accounts-and-budgets
description: Review the Coupa chart of accounts - account types, accounts, account validation rules - and budget lines, including what an account code means, which charts exist, what validation applies, and how much budget remains. Use for finance and accounting questions about Coupa coding and budgets.
---

# Chart of Accounts and Budgets

Use the Coupa connector. Call its operations by their operation Id, such as `ListAccountTypes` and `ListBudgetLines`. This skill is read-only.

## When to use this skill

- The user asks about charts of accounts, account codes, segment values, validation rules or budget availability.
- Cue phrases: "what charts of accounts do we have", "find account 6100", "which accounts are inactive", "what validation applies to this chart", "how much budget is left for marketing".

## How to do it

1. Start with the chart. Call `ListAccountTypes` (by `name` or `active`) to list charts of accounts and their currency. Use `GetAccountType` for one chart.
2. Find accounts with `ListAccounts`. Filter by `account-type[name]` to stay inside one chart, and by `code`, `name` or `active`. Account codes join the segments with hyphens, so also read `segment-1`, `segment-2` and so on to explain each part. Use `fields` to return only `id`, `name`, `code`, `active` and the segments when listing many accounts.
3. For validation, call `ListAccountValidationRules` and read each rule's `error-message` and its `segment-N-condition`, `segment-N-min` and `segment-N-max` values. Explain in plain words which segment combinations a rule allows or blocks.
4. For budgets, call `ListBudgetLines` and read `amount`, `remaining`, `remaining-budget`, `pending_requisitions_amount`, `period`, `owner` and `error-on-overrun`. Use `GetBudgetLine` for one line.
5. Summarize in a table. For budgets, show the total, the pending requisition amount, what remains, and whether the budget blocks overruns.

## What to watch for

- Dynamic charts of accounts create accounts at the time of use, so an expected account may not exist yet.
- `remaining` and `remaining-budget` can differ because pending requisitions count against the budget. Report both and say which you used.
- Budget amounts are in the budget line's currency. Do not add lines in different currencies without converting; use `ListExchangeRates` if the user wants a combined figure and say which rate date you used.
- To change accounts or validation rules, use the maintain-reference-data skill. This skill never writes.
