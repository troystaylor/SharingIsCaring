# Coupa plugin

A Microsoft Copilot plugin for **Copilot Cowork** that reaches Coupa through the [Coupa](../../Coupa/) Power Platform custom connector. The plugin has no remote MCP server URL and no OAuth registration of its own: Coupa sign-in and the endpoint both live in the connector and your Power Platform connection.

| Component | Path |
| --- | --- |
| Connector `coupa` (your deployed Coupa Power Platform custom connector, `ConnectionVault`) | `appPackage/manifest.json` |
| Skills: Lookup Reference Data, Chart of Accounts and Budgets, Supplier Profile, Purchasing Activity Review, Invoice Matching Investigation, Pending Approvals, Projects and Tasks, Maintain Reference Data | `appPackage/skills/*/SKILL.md` |

The skills call the connector's REST operations by operation Id, such as `ListAccounts`, `ListExchangeRates`, `GetSupplier`, `ListMatchingAllocations` and `UpdateDepartment`. Cowork invokes those operations directly, so the connector's MCP tools (`list_reference_data` and the others) are not used here. Those are for Copilot Studio.

The read skills never write. **Maintain Reference Data** creates and updates reference data only after it shows you the exact change and you say yes. No skill deletes anything or issues, cancels, closes, submits or voids a purchase order, invoice or requisition.

## Prerequisites

- **Work IQ Dev Tools** `wiqd` 0.21.0 or later (`npm install -g @microsoft/wiqd@latest`). Earlier versions can't add an OpenAPI custom connector.
- The [Coupa connector](../../Coupa/readme.md), deployed and working, with a Coupa OIDC client that has the scopes for the operations you plan to use.
- The Power Platform CLI (`pac`) to look up the connector's API name.

## Setup

Cowork looks for the connector in its own Power Platform environment, **Copilot Cowork**, not in your default environment. A connector that exists only elsewhere fails with "Could not verify connection". Deploy the Coupa connector to the environment your plugin host uses. The Copilot Cowork environment has no Dataverse, so deploy with `paconn` there:

```powershell
paconn login
paconn create --env <YOUR_ENVIRONMENT_ID> --api-def apiDefinition.min.json --api-prop apiProperties.json --script script.csx --secret <YOUR_CLIENT_SECRET>
```

Use the minified definition described in the connector readme, and the filled-in copies of the files.

1. **Deploy the connector** to that environment as described above.
2. **Register the redirect URL.** Read the generated per-connector redirect URL from the deployed connector and add it to your Coupa OIDC client's redirect URIs.
3. **Find the connector's API name** with `pac connection list`. It's the part of the **API Id** after `/apis/`, in the form `shared_<connector name>-<environment suffix>`.
4. **Set the reference.** Copy `env/.env.dev.user.sample` to `env/.env.dev.user` and set `COUPA_CONNECTOR_REFERENCE_ID` to the API name. The manifest reads that variable. The file is gitignored because the suffix is specific to your environment.
5. **Create a connection** to the connector in that environment and sign in to Coupa.

## Build and test

```powershell
wiqd auth login --interactive
wiqd plugin validate
wiqd plugin provision --env dev
wiqd plugin package --env dev          # only after provision
wiqd plugin validate --mode deep --env dev
wiqd plugin share --scope users --email <address> --env dev
```

If `package` or deep validation reports `COUPA_CONNECTOR_REFERENCE_ID` missing, set it in the shell: `$env:COUPA_CONNECTOR_REFERENCE_ID = "<api name>"`. Raise `version` in `appPackage/manifest.json` before provisioning a changed package again. Add `--env dev` to `share` and `package`; they default to `local`.

Copy `env/.env.dev.sample` to `env/.env.dev` before your first provision. `wiqd plugin provision` fills in the generated IDs, and the file is gitignored.

## Tool exposure

The OpenAPI connector shape is **devPreview-only**. The plugin stores only a pointer to the connector; the platform resolves the endpoint and operations at runtime. Cowork asks you to approve a write before it runs, and the Maintain Reference Data skill also asks for your confirmation first.

Cowork can't use an operation whose request body is defined by `x-ms-dynamic-schema`. The Coupa connector declares every request body statically, so create and update operations work from Cowork without changes.

## Notes

- Every call runs as the signed-in Coupa user, so Coupa roles, content groups, account groups and API scopes apply. An operation fails with `403 Forbidden` when the OIDC client lacks its scope.
- Open Plugin export isn't supported for `ConnectionVault` connectors.
- Replace the default icons (`appPackage/color.png` 192x192 and `appPackage/outline.png` 32x32) with your own artwork before publishing.
- Admins approve and assign plugins in the Microsoft 365 admin center under **Agents > Tools**.
