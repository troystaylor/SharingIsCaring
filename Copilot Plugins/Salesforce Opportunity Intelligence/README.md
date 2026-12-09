# Salesforce Opportunity Intelligence

Microsoft Copilot plugin for analyzing Salesforce opportunities. It connects to the Salesforce hosted `sobject-reads` MCP server (`https://api.salesforce.com/platform/mcp/v1/platform/sobject-reads`) and pairs Salesforce records with meeting, email and chat evidence that Copilot can already reach in Microsoft 365. Read-only: it creates, changes and deletes nothing in Salesforce. Every call runs as you, so Salesforce permissions and sharing rules apply.

| Component | Path |
| --- | --- |
| Connector `salesforce-opportunity-intelligence` (remote MCP, OAuth through the Teams Developer Portal) | `appPackage/manifest.json` |
| Skills | `appPackage/skills/*/SKILL.md` |

| Skill | What it does |
| --- | --- |
| `opportunity-intelligence` | A deep read of one opportunity: snapshot, momentum, people, what was heard in meetings and email, open questions and next steps |
| `spiced-qualification` | A SPICED assessment (Situation, Pain, Impact, Critical Event, Decision). Each element gets a rating, its evidence and the next discovery questions |
| `pipeline-risk-analysis` | Risk flags across a rep, team or account pipeline: past due, slipped, stalled, quiet, no next step, single-threaded, concentration |
| `account-opportunity-brief` | All open and recent opportunities for one account with people, recent and upcoming meetings, and a watch list |

## How SPICED qualification works

The skill reads the opportunity, any custom fields your org already uses for qualification, contact roles and activity from Salesforce. It then looks for what the customer said in meetings, email and chats over the last 90 days. It sorts the evidence into the five elements and weighs customer statements above seller notes. An element with no evidence is rated Missing, and Impact counts as Strong only when a quantified effect appears. The result is an assessment of the evidence it found, not a forecast. It can draft notes for you to paste into Salesforce, but it can't write to Salesforce.

## Configure for your organization

The skills read your field names from Salesforce (`getObjectSchema`), so they pick up a preferred amount field, stage names and custom qualification fields. To change the rating rules or the report layout, edit `appPackage/skills/spiced-qualification/SKILL.md`. To change the risk thresholds, edit the flag table in `appPackage/skills/pipeline-risk-analysis/SKILL.md`.

## Setup

1. **Salesforce org**: an admin activates the `sobject-reads` server in Setup > MCP Servers. Salesforce hosted MCP is intended for customers with Flex Credits and may be billed.
2. **External Client App** in Salesforce (Connected Apps are not supported):
   - Enable OAuth. Callback URL `https://teams.microsoft.com/api/platform/v1.0/oAuthRedirect`.
   - OAuth scopes: Access MCP servers (`mcp_api`) and Perform requests at any time (`refresh_token`). Add nothing else.
   - Security: select **Issue JSON Web Token (JWT)-based access tokens for named users**.
   - Require a client secret for the web server flow. Keep PKCE enabled.
   - Allow up to 30 minutes after creating or changing the app before you test.
3. **Teams Developer Portal** ([dev.teams.microsoft.com/tools](https://dev.teams.microsoft.com/tools)) > Tools > OAuth client registration > Register client:
   - **Registration name**: for example `Salesforce hosted MCP`.
   - **Base URL**: `https://api.salesforce.com/platform/mcp/v1` (sandbox or scratch orgs: `https://api.salesforce.com/platform/mcp/v1/sandbox`). If sign-in or tool calls fail, register the server's full URL instead.
   - **Restrict usage by org**: **My organization only** for one tenant, or **Any Microsoft 365 organization** for several.
   - **Restrict usage by app**: **Any Teams app**. Don't bind it to an app ID, or every tool call returns 404.
   - **Client ID** and **Client secret**: the External Client App's consumer key and secret.
   - **Authorization endpoint**: `https://login.salesforce.com/services/oauth2/authorize` (`https://test.salesforce.com/...` for a sandbox).
   - **Token endpoint** and **Refresh endpoint**: `https://login.salesforce.com/services/oauth2/token` (`https://test.salesforce.com/...` for a sandbox).
   - **Scope**: `mcp_api refresh_token`.
   - **Enable Proof Key for Code Exchange (PKCE)**: on.
   - After you save, the portal shows the **OAuth client registration ID**.
4. Copy `env/.env.dev.user.sample` to `env/.env.dev.user` and set `SALESFORCE_OAUTH_REFERENCE_ID=<registration ID>`. One registration can serve every Salesforce plugin. The manifest only references the variable.

## Build and test

```powershell
wiqd auth login --interactive
wiqd plugin validate --mode source
wiqd plugin provision --env dev
wiqd plugin package --env dev          # only after provision
wiqd plugin validate --mode package --package-file appPackage/build/appPackage.dev.zip
wiqd plugin share --scope users --email <address>
```

If `package` reports `SALESFORCE_OAUTH_REFERENCE_ID` missing, set it in your shell: `$env:SALESFORCE_OAUTH_REFERENCE_ID = "<registration ID>"`. Raise `version` in `appPackage/manifest.json` before you upload a rebuilt package.

When the plugin is ready, ask your Microsoft 365 admin to review and assign it under **Microsoft 365 admin center > Agents > Tools**.

## Test it

- "What's going on with the Acme platform renewal opportunity?"
- "Run SPICED on the Contoso expansion deal."
- "Which deals in my pipeline are at risk this quarter?"
- "Give me a brief on every open opportunity with Fabrikam."

## Troubleshooting

| Symptom | Likely cause and fix |
| --- | --- |
| Sign-in succeeds but every tool call returns 404 | The OAuth client registration is bound to one Teams app. Set **Restrict usage by app** to **Any Teams app**. |
| You're asked to sign in again after a few hours | The Microsoft token store doesn't refresh these tokens. Sign in again. |
| SPICED shows most elements as Missing | The skill found no meetings, email or chats for the account. Check that meeting recaps or transcripts exist and that you can open them. |
| Close date history is missing from pipeline risk | Field history tracking isn't on for the close date. The skill then flags only past-due dates. |

## Known limits

- This plugin includes the same `sobject-reads` server as the Salesforce SObject Reads plugin. Install one of them, not both, to avoid duplicate tools.
- The Microsoft 365 evidence comes from what Copilot can already reach for you. Meetings without a recap or transcript can't contribute.
- Replace the placeholder icons in `appPackage/color.png` (192x192) and `outline.png` (32x32) before you publish.
