---
name: custom-queries
description: Answer ad hoc questions about Gainsight CS data by exploring object schemas and running queries - for example companies with ARR over a threshold, accounts by stage, or what fields and picklist values exist. Use when the question doesn't fit a prebuilt report, or when someone asks what fields, objects or values are available in Gainsight.
---

# Custom queries

Apply `gainsight-access` first. This skill only reads.

## Steps

1. **Understand the question.** Identify the object (Company, Relationship, CTA, Success Plan, Timeline or another), the fields to return, the filters and the sort. Ask one short question if the object or a threshold is ambiguous.
2. **Learn the schema.** Call Get Object Metadata for the object to get real field names, data types and lookups. Call Get Picklist Values for any picklist you filter on and use the values exactly. If the user is only asking what exists, answer from this step and stop.
3. **Scope.** When the user means their own accounts, call Get Portfolio Filters and apply those conditions. Otherwise run across the data they can see, and say so.
4. **Run.** Call Run Query with the fields, filters and sort. Limit the fields to what the user needs. Page with Get Records until done or a cap you state.
5. **Answer.** Give the result as a table and a one-line answer to the question. State the filters you applied, the object and the number of rows. If a field you wanted isn't on the object, or the object is inactive for AI use, say so and don't substitute another field silently.

## Rules

- Never guess a field name. A misspelled field can return unfiltered data, so check that the result matches the filter you asked for.
- Use Resolve Customer and Resolve User for names, and use the returned GSIDs in filters.
- Keep money, dates and ratings in the units the field uses, and name the currency or unit if metadata shows one.
- Aggregates (totals, averages) come from the rows you read. If you didn't read every row, say the number is partial.
