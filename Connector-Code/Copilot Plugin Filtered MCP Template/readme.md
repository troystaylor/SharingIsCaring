# Copilot Plugin Filtered MCP Template

A reusable Power Platform connector template for exposing a **curated, filtered subset of tools from an existing remote MCP server you don't own and can't modify**. Clone this folder once per upstream server (Zendesk, or any other vendor-hosted MCP server), configure it, and only the tools you explicitly allow ever become callable — everything else the upstream server advertises stays invisible.

## When to use this instead of other templates

| You have | Use |
|---|---|
| An existing remote MCP server you can't change, and you want to expose only some of its tools | **This template** |
| No existing server — you're authoring tools from scratch against a REST API | [Power MCP Template v3](../Power%20MCP%20Template%20v3/) / [Power Mission Control Template](../Power%20Mission%20Control%20Template/) |
| The same REST→MCP conversion, but as a hosted ASP.NET Core gateway instead of a Power Platform connector | [Copilot Plugin API Gateway](../Copilot%20Plugin%20API%20Gateway/) |

## Why filtering happens in two places

This connector is consumed two different ways, and each one needs its own filter:

- **Cowork plugins** invoke a Power Platform connector by its **REST operation Id**, not by MCP tool name. The upstream server's `tools/list` is never consulted for this path — the only tools Cowork can ever call are the ones with their own typed operation in `apiDefinition.swagger.json`.
- **Copilot Studio** (and any other MCP client) talks to this connector's `InvokeMCP` operation as real MCP JSON-RPC. For that path, `script.csx` fetches the upstream server's real `tools/list` and filters it down to the same allowlist before returning it, and rejects `tools/call` for anything not on that list.

Both paths read from the same `AllowedTools` dictionary in `script.csx`, so you only maintain one allowlist.

## Setup

1. **Copy this folder** to a new top-level connector folder named for the service you're wrapping (e.g. `Zendesk MCP Proxy/`).
2. **Point it at the real upstream server.** In `apiDefinition.swagger.json`, set `host` to the upstream MCP server's hostname, and make sure the `/mcp` path matches its real JSON-RPC endpoint path. If the server's path differs, update both the swagger path and the `UpstreamMcpPath` constant in `script.csx` to match.
3. **Set the upstream credential.** The template ships with a static API key (`connectionParameters.api_key`), forwarded as `Authorization: Bearer <key>` via the `setheader` policy. If the upstream server requires full OAuth instead, replace that connection parameter with an `oauthSetting` block (see the `custom-connector-creation` skill) — `script.csx` already reuses whatever the platform attaches to the inbound request's `Authorization` header, so no script changes are needed either way.
4. **Choose which tools to allow.** Run `generate-tool-wrappers.prompt.md` against the real upstream server (give it the server URL/credentials, or a pasted `tools/list` response) and tell it which tools you want exposed. It produces, per tool:
   - A typed Swagger operation in `apiDefinition.swagger.json`
   - One entry in the `AllowedTools` dictionary in `script.csx`
   - The operationId appended to `scriptOperations` in `apiProperties.json`
5. **Remove the `ExampleTool` placeholder** from all three files once you've added at least one real tool.
6. **Validate and deploy** per the `custom-connector-creation` and `connector-deployment` skills: run `ppcv ./<your-connector-folder>`, then deploy with PAC CLI.

## Wiring the result into a plugin or agent

- **Cowork / WIQD plugin:** add it as an OpenAPI connector reference, not a remote-mcp one — Cowork calls its REST operations directly:
  ```
  wiqd plugin add connector --kind openapi --name "<Service> (filtered)" \
    --description "Curated subset of <Service> MCP tools" \
    --auth-reference-id "<deployed-connector-logical-name>" --dev-preview
  ```
  (`--dev-preview` is required — OpenAPI connector references in a plugin manifest are devPreview-only.)
- **Copilot Studio:** add the deployed connector directly as an MCP tool; it calls `InvokeMCP`, which is already filtered to the same allowlist.

## Limitations

- **No cross-call session caching.** Each script execution is stateless, so every allowed-tool call performs its own `initialize` handshake against the upstream server before the real call — one extra round trip each time. If your upstream server accepts bare `tools/call`/`tools/list` without a prior handshake, you can remove the handshake step in `SendUpstreamRpcWithHandshakeAsync` and call the method directly.
- **Response pass-through is unmodified.** The template returns the upstream tool's result as-is. Add your own trimming/reshaping in `InvokeAllowedToolAsync` / `HandleFilteredToolsCallAsync` if the upstream responses are too large or need reshaping for Power Platform.
- **One allowlist, two filters.** Forgetting to add a tool to `scriptOperations` (even though it's in `AllowedTools` and has a swagger operation) means Power Platform never routes that operation into the script at all — it silently fails as an unscripted call.

## Troubleshooting

| Symptom | Cause | Fix |
|---|---|---|
| A typed operation returns "Unknown operation" | Operation added to `AllowedTools` but not to `scriptOperations` in `apiProperties.json` | Add the operationId to `scriptOperations` |
| `tools/call` through `InvokeMCP` returns "Tool not available through this connector" | The MCP client requested a tool name not in `AllowedTools.Values` | Confirm the exact upstream tool name (case-sensitive) and add it via the generator prompt |
| 401 from the upstream server | Credential not attached, or upstream auth type doesn't match the `setheader` policy | Confirm the upstream server's auth scheme and header name match what's configured in `apiProperties.json` |
| Upstream call times out or errors intermittently | Server requires a persisted `Mcp-Session-Id` across more than two calls | Extend `SendUpstreamRpcAsync`/`SendUpstreamRpcWithHandshakeAsync` to carry the session id through any additional calls your tool needs |
