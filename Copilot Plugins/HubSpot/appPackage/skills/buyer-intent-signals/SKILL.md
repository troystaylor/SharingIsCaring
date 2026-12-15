---
name: buyer-intent-signals
description: Find and prioritize accounts and contacts showing buyer intent in HubSpot through the MCP connector - search signal records, list the account's signal types, and aggregate signal counts by company. Use when someone asks which accounts are showing interest, who to call first, or what signals an account has.
---

# Buyer intent signals

Apply `hubspot-access` first. This skill uses `search_intent_signals`, which is read-only. If the tool isn't listed, or returns an access or subscription error, say intent signals aren't available to this user and stop.

## Steps

1. **List signal types.** Call the tool to list the account's signal types, so you use only types that exist.
2. **Choose the view.**
   - *Which companies are hot?* Aggregate signal counts by company over a stated period, and rank them.
   - *What is this account doing?* Search signal records for the company or contact, newest first.
3. **Add context.** For the top accounts, read the company record, owner, open deals and last activity date with `search_crm_objects` and `get_crm_objects`. An account with strong signals and no recent touch, or no open deal, is the priority.
4. **Prioritize.** Rank by signal count, recency and whether a deal is already open. State the rule you used.

## Output

- A ranked table: company, signal count, main signal types, latest signal date, owner, open deal, last touch.
- One line per top account on why it matters and one suggested next step.
- A note on the period used.

## Don't

- Don't call an account "ready to buy". A signal shows interest, not intent to purchase.
- Don't create tasks, notes or outreach from signals without a confirmed request. Follow `crm-record-updates` if the user asks.
