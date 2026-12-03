# Salesforce Headless 360 (Beta) — handmade duplicate

> **This is not Microsoft's or Salesforce's official "Salesforce" plugin (Copilotforce).** It is a handmade, unofficial duplicate. The 39 skills below reproduce the official plugin's publicly visible skill *names and descriptions* (pulled from the Microsoft 365 admin center's Agent 365 tool registry and from [Microsoft's own documentation](https://learn.microsoft.com/microsoft-365/copilot/connectors/salesforce-admin-published-federated-connector)), reimplemented against the same Salesforce-hosted MCP server. The step-by-step instructions inside each `SKILL.md` were independently written from those public descriptions; Microsoft and Salesforce's actual internal skill prompts were never available anywhere and are not reproduced here. 

Cowork / Copilot plugin for the Salesforce hosted `headless-360` MCP server (`https://api.salesforce.com/platform/mcp/v1/platform/headless-360`). Four tools: `discover`, `describe`, `dispatch`, `dispatch_readonly`.

| Component | Path |
| --- | --- |
| Connector `salesforce-headless-360` (remote MCP, OAuth) | `appPackage/manifest.json` |
| 39 skills duplicating the official Salesforce (Beta) plugin's skill set | `appPackage/skills/*/SKILL.md` |

<details>
<summary>All 39 skills (click to expand)</summary>

| Skill | What it does |
| --- | --- |
| `account-context` | Brief on an existing account: open deals, risks, stakeholders, owned products, outreach triggers. |
| `account-plan` | Build or retrieve an account plan (vision, priorities, competition, KPIs, relationship risks). |
| `account-tiering` | Rank accounts into action tiers by ICP fit, engagement, and opportunity data. |
| `assign-target-to-sdr` | Assign a Lead/Contact to an active Agentforce Engagement Agent. |
| `calendar-events` | Show a Salesforce Event schedule for a requested window. |
| `call-follow-up` | Draft a follow-up email, internal recap, and/or proposed CRM updates after a call. |
| `call-prep` | Build a pre-meeting brief from account, opportunity, contact, and activity data. |
| `close-plan` | Build a dated mutual action plan or a why-buy/why-now business case. |
| `customer-health` | Assess renewal risk, engagement, and value trends; prepare a business review. |
| `customer-voice` | Compile attributable customer quotes and themes from calls and email. |
| `daily-briefing` | Summarize what the rep needs today: schedule, deals, commitments, unread email. |
| `deal-advance-gap` | Diagnose why one opportunity isn't advancing. |
| `deal-review` | Review a deal's qualification, risks, and next actions (scorecard-aware). |
| `deal-signals` | Weekly sweep of positive/negative signals across open deals. |
| `deal-slip-scenario` | Identify deals at risk of slipping and the forecast impact. |
| `draft-outreach` | Draft a personalized outreach email to one prospect or customer. |
| `event-invite-list` | Build a prioritized customer invite list for an event. |
| `executive-movement` | Check leadership changes against Salesforce contacts and open deals. |
| `expansion-whitespace` | Identify product coverage gaps and expansion plays. |
| `find-internal-answer` | Find an internal policy, approver, asset, or experienced colleague. |
| `forecast-narrative` | Explain a rep's or team's forecast against quota. |
| `handle-objection` | Build a grounded response to a customer objection. |
| `inbox-sweep` | Prioritize and draft replies for unread customer email threads. |
| `lead-triage` | Rank open leads/prospects by fit, intent, and next action. |
| `log-activity` | Log a completed or follow-up Task after confirmation. |
| `pipeline-review` | Review one rep's current pipeline: stage spread, stalled deals, risk. |
| `query-activity-history` | Build an activity timeline for a record from closed Tasks/Events. |
| `renewal-radar` | Scan and compare upcoming or at-risk renewals. |
| `rep-context` | Summarize an internal rep's quarter, activity, and quota attainment. |
| `research-prospect` | Research a net-new company or person before outreach. |
| `salesforce-hygiene-check` | Audit overdue and stale opportunities without changing records. |
| `schedule-meeting` | Propose times, draft an invite, and log the confirmed Event. |
| `stakeholder-map` | Map decision makers, influence, stance, and access paths. |
| `summarize-conversation-transcript` | Summarize a recorded Salesforce call transcript. |
| `team-pipeline` | Review a manager's team pipeline and coaching opportunities. |
| `using-display-widget` | Render assembled Salesforce data as a styled widget. |
| `voice-profile` | Build a reusable writing-voice profile from sent email. |
| `weekly-wrap` | Summarize a rep's or team's sales week. |
| `win-loss-review` | Analyze closed deals for win rates, loss stages, and coaching patterns. |

</details>

Requires API v67.0+ and activating the server in Setup > MCP Servers (Beta). `dispatch` can change CRM data or org configuration and is annotated destructive; several skills (`account-plan`, `assign-target-to-sdr`, `call-follow-up`, `log-activity`, `schedule-meeting`) write data after explicit confirmation. Use a sandbox first. Actions run as the signed-in user and are attributed to them in the audit trail.

## Setup

1. **Salesforce org**: an admin activates the `headless-360` server (Beta) in Setup > MCP Servers. Salesforce hosted MCP is intended for customers with Flex Credits and may be billed.
2. **External Client App** in Salesforce (Connected Apps are not supported):
   - Enable OAuth. Callback URL `https://teams.microsoft.com/api/platform/v1.0/oAuthRedirect`.
   - OAuth scopes: Access MCP servers (`mcp_api`) and Perform requests at any time (`refresh_token`). Add nothing else.
   - Security: select **Issue JSON Web Token (JWT)-based access tokens for named users**; deselect the other options you can.
   - Require a client secret for the web server flow (Teams Developer Portal needs one). Keep PKCE enabled.
   - Allow up to 30 minutes after creating or changing the app before testing.
3. **Teams Developer Portal** ([dev.teams.microsoft.com/tools](https://dev.teams.microsoft.com/tools)) > Tools > OAuth client registration > Register client:
   - **Registration name**: for example `Salesforce hosted MCP`.
   - **Base URL**: `https://api.salesforce.com/platform/mcp/v1` (sandbox or scratch orgs: `https://api.salesforce.com/platform/mcp/v1/sandbox`). A prefix base URL has worked for the SObject plugins; if sign-in or tool calls fail, register the server's full URL instead.
   - **Restrict usage by org**: **My organization only** for one tenant; **Any Microsoft 365 organization** for cross-tenant use.
   - **Restrict usage by app**: **Any Teams app**. Do not bind it to a Teams app ID, or provisioning succeeds and every tool call returns 404.
   - **Client ID** and **Client secret**: the External Client App's consumer key and secret.
   - **Authorization endpoint**: `https://login.salesforce.com/services/oauth2/authorize` (`https://test.salesforce.com/...` for a sandbox).
   - **Token endpoint** and **Refresh endpoint**: `https://login.salesforce.com/services/oauth2/token` (`https://test.salesforce.com/...` for a sandbox).
   - **Scope**: `mcp_api refresh_token`.
   - **Enable Proof Key for Code Exchange (PKCE)**: leave enabled.
   - After saving, the portal shows the **OAuth client registration ID**.
4. Copy the registration ID into `env/.env.dev.user` (copy `env/.env.dev.user.sample`) as `SALESFORCE_OAUTH_REFERENCE_ID=<id>`. One registration can be reused by every Salesforce plugin. Nothing secret is committed; the manifest only references `${{SALESFORCE_OAUTH_REFERENCE_ID}}`.

## Using a sandbox org instead of production

Everything above defaults to production. To point this plugin at a sandbox or scratch org instead:

1. In `appPackage/manifest.json`, change `agentConnectors[0].toolSource.remoteMcpServer.mcpServerUrl` from the production URL to the sandbox URL: `https://api.salesforce.com/platform/mcp/v1/sandbox/platform/headless-360` (confirmed against [Salesforce's own Headless 360 docs](https://developer.salesforce.com/docs/platform/hosted-mcp-servers/guide/headless-360-mcp.html#server-url); note `sandbox` is an inserted path segment, not a replacement for `platform`).
2. Register a separate Teams Developer Portal OAuth client for the sandbox (step 3 above), using `https://test.salesforce.com/services/oauth2/authorize` and `https://test.salesforce.com/services/oauth2/token` for the authorization and token endpoints instead of `login.salesforce.com`, and the sandbox org's own External Client App consumer key/secret.
3. Create the sandbox environment and put the sandbox registration's ID in its own user env file:
   ```powershell
   wiqd plugin add environment --name sandbox --from dev
   ```
   This creates `env/.env.sandbox` and `env/.env.sandbox.user` from the `dev` environment. Set `SALESFORCE_OAUTH_REFERENCE_ID` in `env/.env.sandbox.user` to the sandbox registration's ID, then provision with `wiqd plugin provision --env sandbox` so the production and sandbox copies of the plugin don't share a connection.
4. Bump `version` in `manifest.json` before packaging either copy, same as any other manifest change.

This is the same org-type distinction Salesforce uses everywhere else in the Headless 360 setup (`login.salesforce.com` vs. `test.salesforce.com`); it isn't specific to this being a handmade duplicate.

## Build and test

```powershell
wiqd auth login --interactive
wiqd plugin validate
wiqd plugin provision --env dev
wiqd plugin package --env dev          # only after provision
wiqd plugin validate --mode deep --env dev
wiqd plugin share --scope users --email <address>
```

If `package` or deep validation reports `SALESFORCE_OAUTH_REFERENCE_ID` missing, set it in the shell: `$env:SALESFORCE_OAUTH_REFERENCE_ID = "<id>"`. Bump `version` in `appPackage/manifest.json` before uploading a rebuilt package.

## Known issues

- **Verification:** provisioned to a dev tenant and deep-validated, but not exercised against a live org. Verify the connection before sharing.
- **Skill content is an independent recreation, not the official plugin's source.** Each `SKILL.md`'s `description` frontmatter matches the official Microsoft-published "Salesforce" plugin's skill description verbatim (captured from the Agent 365 tool registry). The step-by-step instructions in the body are hand-authored from that description alone; Microsoft and Salesforce never published the official plugin's actual internal skill logic, so this is a good-faith duplicate, not a copy.
- **Beta server:** its tools and behavior can change.
- **Tokens are not refreshed.** The Salesforce side is fine (a direct `refresh_token` grant succeeds), but the Microsoft OAuth token store does not refresh these tokens: an expired token produces a sign-in prompt instead of a refresh. Expect to sign in again once the access token expires (JWT lifetime equals the Salesforce session timeout, 12 hours at most). Salesforce's hosted MCP 401 responses also omit the `WWW-Authenticate` header.
- **No dynamic client registration.** Salesforce does not publish a registration endpoint, so the manual OAuth registration above is required.
- **Tool definitions come from the live server.** The manifest has no `mcpToolDescription`; a hand-authored copy once caused an SObject `soqlQuery` call to be sent with an empty `query`. The `appPackage/tools/*.json` files are unused leftovers.
- Every call runs as the signed-in user, so Salesforce object permissions, field-level security and sharing rules apply.
- Default icons (`appPackage/color.png` 192x192, `outline.png` 32x32) are placeholders to replace before publishing.
