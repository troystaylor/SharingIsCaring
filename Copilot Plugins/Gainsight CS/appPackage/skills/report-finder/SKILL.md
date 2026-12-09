---
name: report-finder
description: Find and run existing Gainsight CS reports - search the report catalog by keyword, then execute a report and summarize the results with optional filters. Use when someone asks whether a report exists, wants to run a named report such as the Q3 renewal report, or wants the results of a report in a table.
---

# Report finder

Apply `gainsight-access` first. This skill only reads, and it runs only reports the signed-in user can already see in Gainsight.

## Steps

1. **Find the report.** Call Report Search with the user's keywords or report name. Show up to 5 matches with name and description. If there is one clear match, say which one you'll run. If several fit, ask which.
2. **Run it.** Call Fetch Report Data with the report and any filters the user gave, such as company, owner, date range or stage. If the user gave a filter you can't apply to that report, say so and run it unfiltered only if they agree.
3. **Present.** Show the results as a table with the report's own column names, newest or largest first when that is meaningful. Page with Get Records when the report has more rows, and state how many rows you read of the total.
4. **Summarize.** Add 2 or 3 observations that come straight from the rows, such as the biggest values, groups with the most records, or items past a date. Don't add a conclusion the data doesn't support.

## Rules

- Name the report and the time you ran it in the answer, because report data can change.
- If no report matches, say so and offer `custom-queries` to answer the question directly from the data.
- Don't change or create reports. Decline and point the user to Gainsight.
