# HubSpot

Microsoft Copilot plugin for the [remote HubSpot MCP server](https://developers.hubspot.com/docs/apps/developer-platform/build-apps/integrate-with-the-remote-hubspot-mcp-server) at `https://mcp.hubspot.com/`. It exposes every tool the server offers to a custom connector, not only the CRM objects. That covers CRM records and activities, SQL reporting, schema and pipeline administration, segments, campaigns, marketing email, social, landing pages, content analytics, AI search (AEO) visibility, buyer intent signals and conversation search.

Every call runs as the HubSpot user who signs in, respects that user's HubSpot permissions, and is attributed in your HubSpot account's audit log.

## Why this plugin

HubSpot's built-in [HubSpot Agent for Copilot](https://knowledge.hubspot.com/integrations/set-up-and-use-the-hubspot-agent-for-copilot) covers CRM objects and engagements. This plugin connects to the same server through a [custom MCP connector](https://developers.hubspot.com/docs/apps/developer-platform/build-apps/create-a-custom-mcp-connector), and the plugin has no fixed tool list, so Copilot reads the server's live tools and new HubSpot tools work without a plugin update. Skills add task guidance and write safety on top.

## What's included

| Component | Path |
| --- | --- |
| Connector `hubspot-mcp` (remote MCP, OAuth with PKCE through the Teams Developer Portal) | `appPackage/manifest.json` |
| Shared skills: `hubspot-access`, `hubspot-write-safety` | `appPackage/skills/*/SKILL.md` |
| Task skills | `appPackage/skills/*/SKILL.md` |

| Skill | What it does | Tools | Writes |
| --- | --- | --- | --- |
| `crm-record-search` | Find and read records and activities | `search_crm_objects`, `get_crm_objects`, `search_properties`, `get_properties`, `search_owners` | No |
| `crm-reporting-sql` | Counts, sums and group-by across CRM data | `query_crm_data` | No |
| `account-briefing` | One-page brief on a company or contact | CRM search plus activities, conversations and signals | No |
| `deal-pipeline-review` | Pipeline by stage, closing soon, at-risk deals | `search_crm_objects`, `query_crm_data` | No |
| `crm-record-updates` | Create and update records, log activities, associate | `manage_crm_objects` | After confirmation |
| `crm-schema-admin` | Properties, pipelines, association labels, custom objects, renames, activation | `manage_custom_properties`, `manage_custom_pipelines`, `manage_association_labels`, `manage_custom_object_types`, `manage_object_type_renames`, `manage_object_type_activations` | After confirmation |
| `segment-management` | Find, preview, build and maintain segments | `query_segments`, `manage_segment` | After confirmation |
| `campaign-performance` | Campaign metrics, attribution, campaign setup | `read_campaign_data`, `get_campaign_attribution_reports`, `manage_campaign_objects` | After confirmation |
| `marketing-email` | Email analytics, deliverability, drafts | `get_marketing_email_analytics`, `manage_marketing_email` | Drafts, after confirmation |
| `social-posts` | Channels, calendar, performance, post scheduling | `get_social_channels`, `read_social_posts`, `get_social_post_analytics`, `manage_social_posts` | After two confirmations to publish |
| `landing-pages` | Build, edit and publish landing pages | `manage_landing_page` | After confirmation |
| `content-analytics` | Views, submissions and conversion for pages and posts | `get_content_analytics_report` | No |
| `aeo-visibility` | Brand visibility in AI search answers | `get_aeo_metrics`, `manage_aeo_prompts`, `manage_aeo_recommendations` | After confirmation |
| `conversation-search` | Threads, transcripts, emails, notes and files | `search_conversations`, `get_conversation_channel_metadata`, `search_communications` | No |
| `buyer-intent-signals` | Rank accounts by intent signals | `search_intent_signals` | No |
| `meeting-notes-to-crm` | Turn meeting notes into a meeting log, property updates and follow-up tasks | `search_crm_objects`, `manage_crm_objects`, `search_owners` | After one confirmed preview |
| `closed-lost-analysis` | Patterns in lost deals compared with wins | `query_crm_data`, `search_communications`, `search_conversations` | No |
| `my-day-plan` | Prioritized plan from tasks, meetings, deals, tickets and signals | `search_crm_objects`, `search_intent_signals`, `get_user_details` | No |
| `data-quality-audit` | Missing properties, duplicates and structural issues, with fix plan | `query_crm_data`, `search_crm_objects`, `manage_crm_objects` | Fixes, after confirmation |
| `ticket-triage` | Open tickets by priority, age and risk, with thread summaries | `search_crm_objects`, `search_conversations`, `manage_crm_objects` | After confirmation |
| `account-setup` | Who is connected, what is available, onboarding | `get_user_details`, `get_organization_details`, `manage_onboarding`, `discover_hubspot_schema`, `tool_guidance`, `submit_feedback` | After confirmation |

## Not available to custom connectors

HubSpot doesn't offer these tools to custom connectors, so this plugin can't use them:

- `manage_website_page` and `manage_blog_post`: website pages and blog posts can't be created, edited or published.
- `render_asset`: no preview card for content assets.
- `manage_saved_reports`: reports can be calculated with `query_crm_data` but not saved.

Tool availability also varies by your HubSpot subscription, permissions and account configuration. The server has no bulk import or export tools.

## Prerequisites

- A HubSpot account where you can create an MCP connector, which needs a user with access to **Development** in HubSpot.
- A Microsoft Copilot license, and a Microsoft 365 admin to review and assign the plugin.
- [Work IQ Dev Tools (`wiqd`)](https://aka.ms/wiqd/docs) to provision and package the plugin.
- A HubSpot test account is recommended before you connect a production account.

## Setup

1. **Create a HubSpot MCP connector.** In HubSpot, go to **Development > MCP Connectors > Create MCP connector** ([direct link](https://app.hubspot.com/l/mcp-auth-apps/)) and enter:
   - **Name**: for example `HubSpot MCP for Microsoft Copilot`.
   - **Redirect URL**: `https://teams.microsoft.com/api/platform/v1.0/oAuthRedirect`
   - **Icon** and **Description**: optional.

   Open the connector's details page and note the **client ID** and **client secret**. HubSpot doesn't ask you to choose scopes. The scopes follow the tools the server offers when a user connects and the permissions that user grants.
2. **Register the OAuth client in the Teams Developer Portal** ([dev.teams.microsoft.com/tools](https://dev.teams.microsoft.com/tools)) > Tools > OAuth client registration > Register client:
   - **Registration name**: for example `HubSpot MCP`.
   - **Base URL**: `https://mcp.hubspot.com/`
   - **Restrict usage by org**: **My organization only** for one tenant, or **Any Microsoft 365 organization** for several.
   - **Restrict usage by app**: **Any Teams app**. Don't bind it to an app ID, or tool calls return 404.
   - **Client ID** and **Client secret**: from step 1.
   - **Authorization endpoint**: `https://mcp.hubspot.com/oauth/authorize/user`
   - **Token endpoint** and **Refresh endpoint**: `https://mcp.hubspot.com/oauth/v3/token`
   - **Scope**: leave empty. HubSpot's metadata lists no scopes.
   - **Enable Proof Key for Code Exchange (PKCE)**: on. HubSpot supports S256 only.
   - After you save, the portal shows the **OAuth client registration ID**.
3. Copy `env/.env.dev.user.sample` to `env/.env.dev.user` and set `HUBSPOT_MCP_OAUTH_REFERENCE_ID=<registration ID>`. The manifest only references that variable. Keep the client secret out of source control.

## Build and test

```powershell
wiqd auth login --interactive
wiqd plugin validate
wiqd plugin provision --env dev
wiqd plugin package --env dev          # only after provision
wiqd plugin validate --mode deep --env dev
wiqd plugin share --scope users --email <address>
```

If `package` or deep validation reports the reference ID missing, set it in your shell: `$env:HUBSPOT_MCP_OAUTH_REFERENCE_ID = "<registration ID>"`. Raise `version` in `appPackage/manifest.json` before you upload a rebuilt package. Provisioning writes your tenant and app IDs to `env/.env.dev`, which is git-ignored.

When the plugin is ready, ask your Microsoft 365 admin to review and assign it under **Microsoft 365 admin center > Agents > Tools**.

## Test it

After you sign in to HubSpot, choose your account and grant the permissions, try:

- "Which HubSpot account am I connected to, and what can I do in it?"
- "Show my open deals closing this month and which ones look at risk."
- "Brief me on Contoso before my 2 pm call."
- "How many new contacts did we create per month this year, by lifecycle stage?"
- "How did last quarter's webinar campaign perform, and what revenue was attributed?"
- "Here are my notes from the Fabrikam meeting. Update HubSpot and create the follow-up tasks."
- "Why did we lose deals last year? Compare with the ones we won."
- "Plan my day."
- "Audit my contacts for missing data and likely duplicates."
- "Which open tickets need attention first?"

## Permissions and scopes

Each user chooses the permissions during sign-in, so what the plugin can do depends on what the user grants and what the user can do in HubSpot. When HubSpot adds tools, available scopes can change, and users must reconnect to grant new ones. Creating or changing social posts needs the `social.publish` scope. Creating or updating marketing email drafts needs the email content, account details and teams scopes. Quotes (beta) need the optional `manage revenue objects` scope and a Revenue Hub Professional or Enterprise subscription. AEO needs Marketing Hub Professional or Enterprise.

If your account has **Sensitive Data** turned on, HubSpot blocks conversation data through the MCP server.

## Troubleshooting

| Symptom | Likely cause and fix |
| --- | --- |
| Sign-in succeeds but every tool call returns 404 | The OAuth client registration is bound to one Teams app. Set **Restrict usage by app** to **Any Teams app**. |
| HubSpot shows a redirect URL mismatch | The redirect URL on the HubSpot MCP connector must be `https://teams.microsoft.com/api/platform/v1.0/oAuthRedirect`. |
| Authorization fails with a PKCE error | Turn on PKCE in the OAuth client registration. HubSpot requires S256. |
| Tool calls return 401 after some time | The refresh token may have expired or been replaced. Reconnect the connector and sign in again. |
| "Could not verify connection" in Cowork | Capture `tools/list` with a token (for example in MCP Inspector) and add it with `wiqd plugin add connector --tool-description`. |
| A skill says a tool or scope isn't available | Your subscription, permissions or granted scopes don't include it. Reconnect and grant the scope, or ask a HubSpot Super Admin. |
| You expect blog post or website page tools | HubSpot doesn't offer them to custom connectors. See [Not available to custom connectors](#not-available-to-custom-connectors). |
| Conversation search returns nothing | Sensitive Data may be on, or the inbox may be restricted to other users or teams. |
| Calls return 429 | You've reached HubSpot's API rate limit for the connector and account. Wait and try a narrower request. |

## Known limits

- Tool availability depends on your HubSpot subscription and the connector, and HubSpot changes the tool list over time. The skills tell Copilot to read each tool's guidance and use only the tools listed.
- Replace the placeholder icons in `appPackage/color.png` (192x192) and `outline.png` (32x32) before you publish.
- Install this plugin or the built-in HubSpot Agent for Copilot, not both, to avoid duplicate tools.

## Attribution

HubSpot is a trademark of HubSpot, Inc. This is an independent plugin and isn't endorsed by HubSpot. The skills are written for this plugin from HubSpot's [tool documentation](https://developers.hubspot.com/docs/apps/developer-platform/build-apps/remote-mcp-server-tools).
