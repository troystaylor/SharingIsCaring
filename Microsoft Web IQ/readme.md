# Microsoft Web IQ

This dual-purpose custom MCP connector provides typed Web IQ actions for Power Automate and Power Apps and passes MCP requests through to Microsoft's hosted Web IQ MCP server for Copilot Studio. The [Microsoft Web IQ plugin](../Copilot%20Plugins/Microsoft%20Web%20IQ/) provides skills for Microsoft 365 Copilot.

## Prerequisites

- A paid Azure subscription, a Web IQ resource, and a Web IQ AppID. Azure credits cannot be used for Web IQ. Follow [Deploy Microsoft Web IQ with the Azure portal](https://learn.microsoft.com/en-us/web-iq/get-started/deploy-azure-portal) to create the resource and connect it to the Web IQ Developer Portal to obtain an AppID.
- An API key created in [Web IQ Profile Management](https://webiq.microsoft.ai/profiles). Your AppID must be enabled for the services you use.
- A Power Platform environment and permission to create custom connectors and connections.
- [Power Platform CLI](https://learn.microsoft.com/power-platform/developer/cli/introduction) for deployment.

## Deploy and connect

1. Sign in and select your Power Platform environment by ID or URL:

   ```powershell
   pac auth create
   pac env select --environment <YOUR_ENVIRONMENT_ID_OR_URL>
   ```

2. From this folder, create the connector:

   ```powershell
   pac connector create --api-definition-file apiDefinition.swagger.json --api-properties-file apiProperties.json
   ```

3. Create a connection to Microsoft Web IQ in Power Automate, Power Apps, or Copilot Studio and enter your Web IQ API key. The connection sends it in the `x-apikey` header. Protect the key because it grants access to your Web IQ account.
4. In Copilot Studio, add the connector's **Invoke Microsoft Web IQ MCP** endpoint as a tool and select your connection. The hosted server advertises the tools enabled for your AppID.
5. Test a REST action with your connection and verify MCP tool discovery and a tool call in Copilot Studio. Authenticated calls and Copilot Studio MCP discovery have not yet been verified for this connector.

This connector supports API-key authentication and targets the global `api.microsoft.ai` host. Web IQ also supports app-only Microsoft Entra authentication and a separate China endpoint, but neither is configured in this connector. See [Web IQ authentication](https://learn.microsoft.com/en-us/web-iq/get-started/authentication) and the [Web IQ quickstart](https://learn.microsoft.com/en-us/web-iq/get-started/quickstart).

## Actions

| Action | Purpose |
| --- | --- |
| Get cited evidence | Auto or Auto Advanced evidence and citations |
| Search the web | Web page search and passages |
| Search news | News search and passages |
| Search images | Image results and metadata |
| Search videos | Video results and moments |
| Search places | Places, addresses, and photos |
| Browse a page | Indexed or optionally live-crawled page content |
| Invoke Microsoft Web IQ MCP | Pass-through to the hosted MCP server |

## Example: Search the web

In a Power Automate flow, add **Search the web**, select your connection, and provide these inputs:

```json
{
   "query": "latest developments in retrieval augmented generation",
   "maxResults": 10,
   "contentFormat": "passage",
   "maxLength": 3000
}
```

The action returns a `webResults` array. Use each result's `title`, `url`, and `content` in subsequent flow steps. A successful search can return no results; fields may be absent when unavailable. The `traceId` can help Web IQ Support investigate a request.

## Content and scopes

For browse passage requests, provide a nonblank query. Full-document formats require separate Web IQ access. Browse can return HTTP 202 while live crawling is pending: wait until the returned `retryAfter` timestamp, then send the same request again. Check how your flow handles the pending response before relying on this retry pattern.

The web, news, and Auto actions accept a named `scopeName`; scope management is not included. For Auto, a scope restricts **web and news only**: other answer types can contain results outside the scope even when `scopeApplied` is `true`. Restrict `responseFilter` to `web` and `news` when other answer types are not acceptable. The default `failOnMissingScope` is `true`; setting it to `false` can allow unscoped results. A scope is applied per request, so agent instructions alone do not guarantee it is used. See [Filter results with Scopes](https://learn.microsoft.com/en-us/web-iq/guides/create-scopes).

The MCP server exposes `web`, `news`, `images`, `videos`, `places`, and `browse` according to your AppID's permissions. Auto is a REST action, not a documented MCP tool. See [Web IQ MCP](https://learn.microsoft.com/en-us/web-iq/integrations/mcp) and the [API reference](https://learn.microsoft.com/en-us/web-iq/reference/auto). Your connector does not implement or modify the MCP protocol; Microsoft handles it.

## Troubleshooting

| Symptom | Check |
| --- | --- |
| 401 | Verify your API key and recreate the connection if the key changed. |
| 403 or missing MCP tools | Verify the AppID is enabled for the requested service or content format. |
| 429 | Reduce request rate and review your Web IQ limits. |
| Browse returns 202 | Wait until `retryAfter` and retry the same request. |
| MCP tools do not appear in Copilot Studio | Verify the connection and permissions, then test the hosted endpoint and connector transport. |

Web IQ usage is billed separately. See [pricing](https://learn.microsoft.com/en-us/web-iq/resources/pricing).