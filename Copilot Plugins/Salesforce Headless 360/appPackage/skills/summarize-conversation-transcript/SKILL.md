---
name: summarize-conversation-transcript
description: Build a call brief from a Salesforce VoiceCall or VideoCall transcript, covering customer sentiment, decisions, next steps and related opportunities. Use to recall or summarize a recorded Salesforce call. External transcripts: call-follow-up.
---

# Summarize Conversation Transcript

## When to use this skill

- Recalling or summarizing a recorded Salesforce call.
- For an external transcript not stored as a Salesforce call, use call-follow-up instead.

## How to do it

1. Call `discover` for VoiceCall/VideoCall transcript operations on the named record.
2. Call `dispatch_readonly` to pull the transcript and related opportunity.
3. Summarize sentiment, decisions, next steps, and related opportunities.

## What to watch for

- Objects: VoiceCall, VideoCall.
- Read-only.
