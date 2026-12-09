# Gainsight CS

Microsoft Copilot plugin for the [Gainsight CS MCP server](https://support.gainsight.com/docs/set-up-gainsight-cs-mcp-server-integration) on your Gainsight tenant. One connector gives Copilot the [Gainsight AI tools](https://support.gainsight.com/docs/overview-of-ai-tools) to read companies, scorecards, CTAs, Success Plans, Timeline activity, contacts and reports, and to create or update CTAs, Success Plans and Timeline activities. Every call runs as you under your Gainsight permissions, and only the tools your Gainsight admin leaves active are available.

| Component | Path |
| --- | --- |
| Connector `gainsight-cs-mcp` (remote MCP, OAuth 2.1 with PKCE through the Teams Developer Portal) | `appPackage/manifest.json` |
| Shared skills: `gainsight-access`, `gainsight-write-safety` | `appPackage/skills/*/SKILL.md` |
| Task skills | `appPackage/skills/*/SKILL.md` |

| Skill | What it does | Tools it uses | Writes |
| --- | --- | --- | --- |
| `account-briefing` | One-page briefing for an account: health, open work, recent activity, contacts, sentiment | Ask Scorecard, Fetch CTA List, Fetch Success Plan List, Fetch Timeline Activity List, Fetch Customer Contacts, Ask Staircase | No |
| `portfolio-health-review` | Which accounts in your book of business need attention this week | Get Portfolio Filters, Run Query, Ask Scorecard, Fetch CTA List | No |
| `renewal-preparation` | Renewal readiness for one account or the renewals coming up | Run Query, Ask Scorecard, Fetch CTA List, Fetch Success Plan List, Fetch Timeline Activity List, Fetch Customer Contacts | No |
| `cta-management` | Find, create and update CTAs and their tasks | Fetch CTA List, Manage Cockpit Actions | After confirmation |
| `success-plan-management` | Find, create and update Success Plans | Fetch Success Plan List, Manage Success Plan Actions | After confirmation |
| `timeline-logging` | Review the Timeline and log or update calls, meetings and updates | Fetch Timeline Activity List, Create Timeline Activity, Update Timeline Activity | After confirmation |
| `report-finder` | Find and run an existing Gainsight report | Report Search, Fetch Report Data | No |
| `custom-queries` | Ad hoc questions answered from Gainsight data, and schema lookups | Get Object Metadata, Get Picklist Values, Run Query | No |
| `csm-daily-plan` | Prioritized plan for today or this week: overdue and due CTAs, renewals to watch | Get Portfolio Filters, Fetch CTA List, Run Query, Ask Scorecard | No |
| `engagement-gap-scan` | Accounts with no logged customer contact in a set number of days, ranked by renewal, ARR and health | Get Portfolio Filters, Run Query, Fetch Timeline Activity List, Ask Scorecard | No |
| `meeting-followup` | Turn meeting notes into one approved batch of Timeline, CTA and Success Plan updates | Fetch CTA List, Fetch Success Plan List, Fetch Timeline Activity List, Create Timeline Activity, Manage Cockpit Actions, Manage Success Plan Actions | After confirmation |
| `qbr-preparation` | Health, milestones, risks and activity aggregated into the data and storyline for a quarterly or executive business review | Ask Scorecard, Fetch Success Plan List, Fetch Timeline Activity List, Fetch CTA List, Fetch Customer Contacts, Run Query, Ask Staircase | No |
| `customer-health-analysis` | Score, measures, trend and what is driving a change | Ask Scorecard, Fetch CTA List, Fetch Timeline Activity List | No |
| `success-plan-review` | Objectives, owners, due dates and progress of Success Plans, with late and stalled items flagged | Fetch Success Plan List, Get Object Metadata | No |
| `customer-risk-assessment` | Risks on an account or portfolio, each with its evidence | Fetch CTA List, Ask Scorecard, Fetch Timeline Activity List, Run Query, Ask Staircase | No |
| `customer-executive-brief` | A two-minute brief for a leader | Ask Scorecard, Fetch Success Plan List, Fetch CTA List, Fetch Timeline Activity List, Run Query | No |
| `gainsight-approved-update` | Entry point for any write: classify, preview, approve, write once and verify | Manage Cockpit Actions, Manage Success Plan Actions, Create Timeline Activity, Update Timeline Activity | After confirmation |
| `account-handoff` | Transition summary when a new CSM takes over an account | Run Query, Ask Scorecard, Fetch CTA List, Fetch Success Plan List, Fetch Timeline Activity List, Fetch Customer Contacts, Ask Staircase | No |
| `staircase-insights` | Sentiment and risk themes from Staircase AI next to health and activity | Ask Staircase, Ask Scorecard, Fetch Timeline Activity List | No |

All skills rely on the core tools Resolve Customer, Resolve User, Get Object Metadata, Get Picklist Values, Get Activity Types Config and Get Records.

## What the connector can and can't do

- **Reads:** companies and relationships, scorecards, CTAs and their tasks, Success Plans, Timeline activity, end-user contacts, reports you can see in Gainsight, and your portfolio filters.
- **Writes:** create and update CTAs, CTA tasks, Success Plans and Timeline activities.
- **Not supported:** deleting records, updating company fields, changing scorecards and admin configuration. The skills decline these.
- **Staircase:** Ask Staircase works only if your organization uses both Gainsight CS and Staircase AI. `staircase-insights` needs it, and the briefing, renewal, review and handoff skills use it when it's available.

## Setup

You need Gainsight CS SuperAdmin access to create the OAuth application, and permission to register OAuth clients in the Teams Developer Portal.

1. **Choose which tools Copilot can use.** In Gainsight, go to **Administration > AI Settings > AI Tool Management** and turn off any read or write tool you don't want available. All tools and objects are on by default. After you change a tool, users need to reconnect.
2. **Create the Gainsight OAuth application.** Go to **Administration > User Management > Authentication > OAuth Applications > Add Application**:
   - **Name**: for example `Microsoft Copilot`.
   - **Scope**: **Read** for a read-only connection, or **Read/Write** to allow the write skills. The scope caps what the connection can do even when the user has more permissions.
   - **Enable PKCE (Proof Key for Code Exchange)**: on.
   - **Callback URLs**: `https://teams.microsoft.com/api/platform/v1.0/oAuthRedirect`.
   - Click **Add Application**, then copy the **Client ID** and **Client Secret**. The secret is shown once. If you lose it, use **Re-Generate Client Secret**.
3. **Teams Developer Portal** ([dev.teams.microsoft.com/tools](https://dev.teams.microsoft.com/tools)) > Tools > OAuth client registration > Register client:
   - **Registration name**: for example `Gainsight CS`.
   - **Base URL**: your MCP server URL, `https://<your-tenant>.gainsightcloud.com/v1/ds-mcp/mcp`.
   - **Restrict usage by org**: **My organization only** for one tenant, or **Any Microsoft 365 organization** for several.
   - **Restrict usage by app**: **Any Teams app**. Don't bind it to an app ID, or tool calls return 404.
   - **Client ID** and **Client secret**: from step 2.
   - **Authorization endpoint**: `https://<your-tenant>.gainsightcloud.com/v1/authorize`.
   - **Token endpoint** and **Refresh endpoint**: `https://<your-tenant>.gainsightcloud.com/v1/users/oauth/access/token`.
   - **Scope**: `read` or `read_write`, matching the Gainsight application.
   - **Enable Proof Key for Code Exchange (PKCE)**: on.
   - After you save, the portal shows the **OAuth client registration ID**.
4. Copy `env/.env.dev.user.sample` to `env/.env.dev.user` and set:
   - `GAINSIGHT_TENANT_DOMAIN`: your tenant host, for example `your-org.gainsightcloud.com`.
   - `GAINSIGHT_MCP_SERVER_URL`: your tenant base URL followed by `/v1/ds-mcp/mcp`.
   - `GAINSIGHT_OAUTH_REFERENCE_ID`: the registration ID from step 3.

   The manifest only references these variables. Keep the client secret out of source control.

## Build and test

```powershell
wiqd auth login --interactive
wiqd plugin validate
wiqd plugin provision --env dev
wiqd plugin package --env dev          # only after provision
wiqd plugin validate --mode deep --env dev
wiqd plugin share --scope users --email <address>
```

If `package` or deep validation reports a variable missing, set it in your shell, for example `$env:GAINSIGHT_OAUTH_REFERENCE_ID = "<registration ID>"`. Raise `version` in `appPackage/manifest.json` before you upload a rebuilt package. Provisioning writes your tenant and app IDs to `env/.env.dev`, which is git-ignored.

When the plugin is ready, ask your Microsoft 365 admin to review and assign it under **Microsoft 365 admin center > Agents > Tools**.

## Test it

After you sign in to the connector, try:

- "Give me a briefing on Acme before my call."
- "Which of my accounts are red or getting worse?"
- "Prepare the renewal for TechCorp."
- "What should I work on today?"
- "Which of my accounts haven't had a meeting in 45 days?"
- "Here are my notes from the Acme call. Log it and set up the follow-ups."
- "Help me prepare the QBR for Acme."
- "Why did Acme's health score drop?"
- "What are the risks on TechCorp?"
- "How are the Success Plans on Acme tracking?"
- "Give me a two-minute executive brief on Acme."
- "Update the due date on the Acme renewal CTA, and show me the change first."
- "Write a handoff for Acme, I'm handing it to Sam."
- "What's the Staircase sentiment for TechCorp?"
- "Which CTAs are due this week?"
- "Create a risk CTA for Acme, due next Friday."
- "Log this meeting summary on Acme's Timeline."
- "Find reports about renewal health and run the best match."
- "Which companies have ARR over $1 million?"

## Troubleshooting

| Symptom | Likely cause and fix |
| --- | --- |
| Sign-in fails with a redirect or callback error | The Gainsight OAuth application doesn't list `https://teams.microsoft.com/api/platform/v1.0/oAuthRedirect` under **Callback URLs**. Add it. |
| Sign-in succeeds but every tool call returns 404 | The OAuth client registration is bound to one Teams app. Set **Restrict usage by app** to **Any Teams app**. |
| A skill says a write tool isn't available | Your Gainsight admin turned the tool off under **AI Tool Management**, or the OAuth application scope is **Read**. Turn the tool on or change the scope to **Read/Write**, then reconnect. |
| Changes to tools don't show up | Reconnect the connector after an admin changes tools. |
| Results are empty for a company you can see in Gainsight | The object may be inactive under **AI Tool Management > Object Management**, or your Gainsight user lacks access to it. |
| Ask Staircase is missing | Your organization doesn't use Staircase AI with Gainsight CS. |
| Sign-in works, then asks you to sign in again | Gainsight rotates refresh tokens. If a token is used twice, Gainsight ends the whole token chain, so sign in again. |
| "Could not verify connection" in Cowork | Capture `tools/list` with a token (for example in MCP Inspector) and add it with `wiqd plugin add connector --tool-description`. |

## Known limits

- The Gainsight MCP server documents setup for ChatGPT, Claude and Copilot Studio. Sign-in through the Teams Developer Portal token store uses the same OAuth endpoints but isn't covered in Gainsight's documentation.
- The server lists tools by their Gainsight names, so the skills refer to tools by those names and by what they do.
- Objects, fields, scorecard measures and Success Plan milestones depend on how your Gainsight is configured and which objects your admin leaves active. The skills read field names from Get Object Metadata instead of assuming them, and say so when something isn't exposed. Try each skill against your tenant before you roll it out.
- Each Gainsight tenant has its own URL. The plugin connects to one tenant per provisioned copy.
- Replace the placeholder icons in `appPackage/color.png` (192x192) and `outline.png` (32x32) before you publish.
