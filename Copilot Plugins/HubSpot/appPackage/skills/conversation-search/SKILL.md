---
name: conversation-search
description: Search HubSpot conversations and communications through the MCP connector - inbox threads and messages from chat, email, WhatsApp, SMS and Messenger, call and meeting transcripts, email bodies, notes, knowledge base articles and files. Use when someone asks what a customer said, which threads mention a topic, how many conversations came in by channel, or what was discussed on a call.
---

# Conversation and communication search

Apply `hubspot-access` first. This skill is read-only.

## Tools

| Need | Tool |
| --- | --- |
| List inboxes, channels and channel instances, with their IDs | `get_conversation_channel_metadata` |
| Threads and messages by CRM record, time range or keyword, or aggregated by channel, inbox or status | `search_conversations` |
| Text inside calls, emails, notes, meetings, inbox conversations, knowledge base articles and files | `search_communications` |

## Steps

1. **Pick the tool.** Use `search_conversations` for inbox and ticket threads and for counts. Use `search_communications` for what was said or written anywhere, including call transcripts. Use both when the user asks about a customer across all channels.
2. **Get IDs first.** To filter by channel, inbox or instance, call `get_conversation_channel_metadata` and use the IDs it returns.
3. **Scope.** State the record, date range and keywords. Start narrow and widen one step at a time.
4. **Read and summarize.** Quote short excerpts with the date, channel and who said it. Summarize the rest. Don't paste long message bodies.
5. **Aggregate.** For "how many by channel or status", use the aggregation option instead of counting pages by hand, and state the range.

## Limits to mention

- Sensitive Data turned on in the account blocks conversation data through the MCP server.
- Inbox access can be restricted to certain users or teams, so the user sees only what they can open in HubSpot. Help desk conversations are visible to everyone.
- Only some file types under a size limit are indexed, and search isn't semantic. If a search finds nothing, try the exact words people would use.

## Privacy

Conversations contain personal data. Use only what answers the question, don't copy it into notes or other records unless the user asks, and don't guess at someone's identity from a message.
