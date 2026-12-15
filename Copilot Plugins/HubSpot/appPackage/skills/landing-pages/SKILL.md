---
name: landing-pages
description: Inspect, draft and edit HubSpot landing pages through the MCP connector - read modules and templates, create a page from a template, edit content, styles and metadata, clone, review revisions and publish after confirmation. Use when someone asks to build or change a landing page.
---

# Landing pages

Apply `hubspot-access` first. Writes also follow `hubspot-write-safety`. This skill uses `manage_landing_page`.

Website pages and blog posts aren't available through this plugin's connector, so don't promise to edit them. If asked, say so and point the user to HubSpot.

## Steps

1. **Find or choose.** To edit, find the page by name and read its content, modules and metadata first. To create, list the available templates and module types and let the user pick. Don't guess a template.
2. **Plan the edit.** Write the change as a short list: what module, what text, what style, what metadata (title, meta description, URL slug).
3. **Preview and confirm.** Show the new copy in full and the fields that change. Creating a page from a template needs an explicit yes.
4. **Write.** Writes are sequential, so make one call at a time and check each result before the next. If one fails, stop and report which were applied.
5. **Review.** Read the page back and summarize it. There is no preview card, so give the page ID and the HubSpot link if the tool returns one, and ask the user to review it in HubSpot.
6. **Publish.** Publishing, and restoring a revision, each need a separate explicit yes that names the page, the URL and what will go live. Before publishing, check title, meta description and that required form or call-to-action modules are present.

## Copy

Write for the stated audience, one call to action per page, no invented customer names, statistics or claims. Mark placeholders clearly and don't publish with placeholders in the copy.

## Don't

- Don't publish to replace a live page without showing the diff and getting a yes.
- Don't change a page you weren't asked to touch.
