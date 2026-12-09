# Customer Account Context

Microsoft Copilot plugin that brings together context about a customer account from sources your organization already has: product usage and adoption, product ideas and feature requests, customer training, customer references and approved public information. It currently has no connector of its own. The skills use tools from other plugins you have installed, Microsoft 365 files, email and meetings you can already access, and data you attach. Every brief shows which sources were and weren't available.

| Skill | What it does |
| --- | --- |
| `account-adoption-analysis` | Licensed versus active users, trends, depth and spread of feature use, and thin areas |
| `customer-feedback-synthesis` | Groups product ideas, feature requests and customer feedback into themes with counts, status and examples |
| `training-gap-analysis` | Compares training and certification records with the roles and products an account uses, and lists the gaps |
| `account-context-brief` | One brief across all sources, with a source coverage table |

## Sources and connectors

| Source | Where the skills look today | Add a connector when you have |
| --- | --- | --- |
| Product usage and adoption | Other installed plugins, files you attach, numbers you give | A hosted MCP server or connector for your analytics or customer success system |
| Product ideas and feature requests | Other installed plugins, files, email and meetings | A hosted MCP server for your ideas or roadmap tool |
| Customer training | Other installed plugins, files you attach | A hosted MCP server for your learning platform |
| Customer references | Files and email you can access | A reference database connector |
| Approved public information | Sources your organization has approved | None needed |

The skills don't change when you add a connector, because they work from whatever tools Copilot has. To add a remote MCP connector from this folder:

```powershell
wiqd plugin add connector --name "<Display name>" --description "<What it returns>" --kind remote-mcp --url https://<server>/mcp --auth-type oauth --auth-reference-id <registration id>
```

Register OAuth or API key credentials in the Teams Developer Portal first, and keep secrets out of this repo. Add the connector's host to `validDomains` in `appPackage/manifest.json`.

## Build and test

```powershell
wiqd auth login --interactive
wiqd plugin validate --mode source
wiqd plugin provision --env dev
wiqd plugin package --env dev          # only after provision
wiqd plugin validate --mode package --package-file appPackage/build/appPackage.dev.zip
wiqd plugin share --scope users --email <address>
```

Raise `version` in `appPackage/manifest.json` before you upload a rebuilt package. When the plugin is ready, ask your Microsoft 365 admin to review and assign it under **Microsoft 365 admin center > Agents > Tools**.

## Test it

- "How is Contoso using the product compared with their licenses?" (attach a usage export)
- "What have they asked for in the last year, and what's still open?"
- "Which of Fabrikam's teams haven't finished onboarding training?" (attach the training export)
- "Give me a full account brief on Acme and tell me what sources you couldn't reach."

## Troubleshooting

| Symptom | Likely cause and fix |
| --- | --- |
| A skill says no usage or training data was available | The skills can't reach those systems yet. Attach an export, or add a connector. |
| The brief has an empty section | That source wasn't available. Check the source coverage table. |
| Numbers differ from your dashboard | The skills calculate from the data they were given, for the period they state. Check the period and the data date. |

## Known limits

- Without connectors the skills depend on what you provide, so results are only as complete as that data.
- The skills use only sources your organization has approved for public information, and ask when they don't know which.
- Replace the placeholder icons in `appPackage/color.png` (192x192) and `outline.png` (32x32) before you publish.
