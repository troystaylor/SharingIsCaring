---
name: using-display-widget
description: Render assembled Salesforce data as a styled widget using either a hydrated dynamic definition or a registered widget with props. Use when a skill needs a composed visual presentation or guidance on rendering mode, structure and supported tiles.
---

# Using Display Widget

## When to use this skill

- A skill's result needs a composed visual presentation instead of plain text.
- Unsure which rendering mode, structure, or tiles are supported for the data at hand.

## How to do it

1. Determine whether a hydrated dynamic widget definition exists for the data, or whether a registered widget with props should be used instead.
2. Match the data shape to the supported tile types and structure for the chosen widget.
3. Render the widget with the gathered data rather than a plain-text table when the host supports it.
4. Fall back to a plain-text summary if the widget can't be rendered.

## What to watch for

- This is a presentation skill, not a data-retrieval skill; pair it with the skill that actually gathered the data.
- Don't force a widget where a short text answer is clearer.
