using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

// ════════════════════════════════════════════════════════════════════════
//  Copilot Plugin Filtered MCP Template
//
//  Proxies a curated subset of tools from an existing remote MCP server you
//  do not own or cannot modify. The upstream server sees only initialize /
//  tools/list / tools/call for the tools you've allowed — this connector
//  never changes the upstream server itself.
//
//  Two consumption paths, both filtered from the same AllowedTools map:
//    - Typed operations (ExampleTool, ...) — what a Cowork plugin actually
//      calls. Cowork invokes Power Platform connectors by REST operation
//      Id, not by MCP tool name, so each allowed tool needs its own
//      operation in apiDefinition.swagger.json AND an entry here.
//    - InvokeMCP — a filtered JSON-RPC endpoint for Copilot Studio or any
//      other MCP client. tools/list and tools/call are restricted to the
//      same AllowedTools map.
//
//  Use generate-tool-wrappers.prompt.md against the real upstream server to
//  produce the swagger operation + AllowedTools entry for each tool you
//  choose to expose.
// ════════════════════════════════════════════════════════════════════════

public class Script : ScriptBase
{
    // ── Application Insights (optional, hardcoded, disabled by default) ───
    private const bool APP_INSIGHTS_ENABLED = false;
    private const string APP_INSIGHTS_KEY = "[INSERT_YOUR_APP_INSIGHTS_INSTRUMENTATION_KEY]";
    private const string APP_INSIGHTS_ENDPOINT = "https://dc.applicationinsights.azure.com/v2/track";

    // ── Allowed tools ──────────────────────────────────────────────────────
    // Maps this connector's operationId -> the upstream server's real tool
    // name. Only tools listed here are ever reachable through this
    // connector, in either consumption path. Everything else the upstream
    // server advertises is invisible and uncallable.
    private static readonly Dictionary<string, string> AllowedTools = new Dictionary<string, string>
    {
        // TODO: generated entries go here, e.g.:
        // ["SearchTickets"] = "search_tickets",
        ["ExampleTool"] = "example_tool"
    };

    // Path of the upstream MCP server's real JSON-RPC endpoint, relative to
    // the connector's configured host (see apiDefinition.swagger.json's
    // "host"). Keep this in sync with the InvokeMCP operation's path —
    // that's the one real upstream call this template ever makes.
    private const string UpstreamMcpPath = "/mcp";

    public override async Task<HttpResponseMessage> ExecuteAsync()
    {
        try
        {
            if (AllowedTools.TryGetValue(this.Context.OperationId, out var upstreamToolName))
            {
                return await InvokeAllowedToolAsync(upstreamToolName).ConfigureAwait(false);
            }

            switch (this.Context.OperationId)
            {
                case "InvokeMCP":
                    return await HandleMcpAsync().ConfigureAwait(false);
                default:
                    return CreateErrorResponse($"Unknown operation '{this.Context.OperationId}'.", 400);
            }
        }
        catch (Exception ex)
        {
            await LogToAppInsightsAsync("ConnectorException", new Dictionary<string, string>
            {
                ["operationId"] = this.Context.OperationId,
                ["message"] = ex.Message
            }).ConfigureAwait(false);
            return CreateErrorResponse("Unexpected connector error.", 500);
        }
    }

    // ── Typed operation path (Cowork / Power Automate / Power Apps) ───────

    private async Task<HttpResponseMessage> InvokeAllowedToolAsync(string upstreamToolName)
    {
        var body = await this.Context.Request.Content.ReadAsStringAsync().ConfigureAwait(false);
        var arguments = string.IsNullOrWhiteSpace(body) ? new JObject() : JObject.Parse(body);

        var payload = await CallUpstreamToolAsync(upstreamToolName, arguments).ConfigureAwait(false);

        if (payload["error"] != null)
        {
            var errorMessage = payload["error"]["message"]?.ToString() ?? "Upstream MCP error.";
            await LogToAppInsightsAsync("UpstreamToolError", new Dictionary<string, string>
            {
                ["tool"] = upstreamToolName,
                ["message"] = errorMessage
            }).ConfigureAwait(false);
            return CreateErrorResponse(errorMessage, 502);
        }

        var result = payload["result"] as JObject ?? new JObject();
        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(result.ToString(Newtonsoft.Json.Formatting.None), Encoding.UTF8, "application/json")
        };
    }

    // ── Hybrid MCP path (Copilot Studio / other MCP clients) ──────────────

    private async Task<HttpResponseMessage> HandleMcpAsync()
    {
        var body = await this.Context.Request.Content.ReadAsStringAsync().ConfigureAwait(false);
        var request = JObject.Parse(body);

        var method = request["method"]?.ToString();
        var id = request["id"];
        var @params = request["params"] as JObject ?? new JObject();

        switch (method)
        {
            case "initialize":
                return CreateJsonRpcSuccessResponse(id, new JObject
                {
                    ["protocolVersion"] = "2024-11-05",
                    ["capabilities"] = new JObject { ["tools"] = new JObject { ["listChanged"] = false } },
                    ["serverInfo"] = new JObject
                    {
                        ["name"] = "filtered-mcp-proxy", // TODO: rename to your connector
                        ["version"] = "1.0.0"
                    }
                });

            case "initialized":
            case "notifications/initialized":
            case "notifications/cancelled":
            case "ping":
                return CreateJsonRpcSuccessResponse(id, new JObject());

            case "tools/list":
                return await HandleFilteredToolsListAsync(id).ConfigureAwait(false);

            case "tools/call":
                return await HandleFilteredToolsCallAsync(@params, id).ConfigureAwait(false);

            default:
                return CreateJsonRpcErrorResponse(id, -32601, "Method not found", method);
        }
    }

    private async Task<HttpResponseMessage> HandleFilteredToolsListAsync(JToken id)
    {
        var payload = await SendUpstreamRpcWithHandshakeAsync("tools/list", new JObject()).ConfigureAwait(false);
        var upstreamTools = payload["result"]?["tools"] as JArray ?? new JArray();

        var allowedNames = new HashSet<string>(AllowedTools.Values, StringComparer.Ordinal);
        var filtered = new JArray(upstreamTools.Where(t => allowedNames.Contains(t["name"]?.ToString())));

        return CreateJsonRpcSuccessResponse(id, new JObject { ["tools"] = filtered });
    }

    private async Task<HttpResponseMessage> HandleFilteredToolsCallAsync(JObject @params, JToken id)
    {
        var toolName = @params["name"]?.ToString();
        if (string.IsNullOrEmpty(toolName) || !AllowedTools.Values.Contains(toolName, StringComparer.Ordinal))
        {
            return CreateJsonRpcErrorResponse(id, -32602, "Tool not available through this connector", toolName);
        }

        var arguments = @params["arguments"] as JObject ?? new JObject();
        var payload = await CallUpstreamToolAsync(toolName, arguments).ConfigureAwait(false);

        if (payload["error"] != null)
        {
            // Surface upstream tool failures as MCP tool errors, not JSON-RPC errors,
            // so the calling agent sees a normal (if failed) tool result.
            return CreateJsonRpcSuccessResponse(id, new JObject
            {
                ["content"] = new JArray
                {
                    new JObject { ["type"] = "text", ["text"] = payload["error"]["message"]?.ToString() ?? "Upstream error" }
                },
                ["isError"] = true
            });
        }

        // Upstream tool results are already MCP-shaped (content[]/isError) — pass through unchanged.
        var upstreamResult = payload["result"] as JObject ?? new JObject();
        return CreateJsonRpcSuccessResponse(id, upstreamResult);
    }

    // ── Upstream MCP client (talks to the real server you cannot modify) ──

    private Uri UpstreamMcpUri()
    {
        var authority = this.Context.Request.RequestUri.GetLeftPart(UriPartial.Authority);
        return new Uri(authority + UpstreamMcpPath);
    }

    private HttpRequestMessage BuildUpstreamRequest(JObject rpcBody, string sessionId)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, UpstreamMcpUri())
        {
            Content = new StringContent(rpcBody.ToString(Newtonsoft.Json.Formatting.None), Encoding.UTF8, "application/json")
        };

        // Reuse whatever credential Power Platform attached to the inbound
        // request for this connection (the setheader policy's Authorization
        // header, or an OAuth bearer token if you swapped to oauthSetting).
        if (this.Context.Request.Headers.Authorization != null)
        {
            request.Headers.Authorization = this.Context.Request.Headers.Authorization;
        }

        if (!string.IsNullOrEmpty(sessionId))
        {
            request.Headers.TryAddWithoutValidation("Mcp-Session-Id", sessionId);
        }

        return request;
    }

    private async Task<(JObject payload, string sessionId)> SendUpstreamRpcAsync(string method, JObject @params, string sessionId = null)
    {
        var rpcRequest = new JObject
        {
            ["jsonrpc"] = "2.0",
            ["id"] = Guid.NewGuid().ToString(),
            ["method"] = method,
            ["params"] = @params ?? new JObject()
        };

        var response = await this.Context.SendAsync(BuildUpstreamRequest(rpcRequest, sessionId), this.CancellationToken).ConfigureAwait(false);

        var newSessionId = sessionId;
        if (response.Headers.TryGetValues("Mcp-Session-Id", out var values))
        {
            newSessionId = values.FirstOrDefault() ?? sessionId;
        }

        var raw = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
        var payload = string.IsNullOrWhiteSpace(raw) ? new JObject() : JObject.Parse(raw);
        return (payload, newSessionId);
    }

    /// <summary>
    /// Performs the initialize handshake, then the requested call, within this
    /// single script execution. Each execution is stateless, so there is no
    /// cross-request session cache — this costs one extra upstream round trip
    /// per connector call. If your upstream server accepts bare tools/list or
    /// tools/call requests without a prior initialize, you can drop the
    /// handshake call and send `method`/`params` directly instead.
    /// </summary>
    private async Task<JObject> SendUpstreamRpcWithHandshakeAsync(string method, JObject @params)
    {
        var (_, sessionId) = await SendUpstreamRpcAsync("initialize", new JObject
        {
            ["protocolVersion"] = "2025-06-18",
            ["capabilities"] = new JObject(),
            ["clientInfo"] = new JObject { ["name"] = "copilot-plugin-filtered-mcp-proxy", ["version"] = "1.0.0" }
        }).ConfigureAwait(false);

        var (payload, _) = await SendUpstreamRpcAsync(method, @params, sessionId).ConfigureAwait(false);
        return payload;
    }

    private Task<JObject> CallUpstreamToolAsync(string toolName, JObject arguments)
    {
        return SendUpstreamRpcWithHandshakeAsync("tools/call", new JObject
        {
            ["name"] = toolName,
            ["arguments"] = arguments ?? new JObject()
        });
    }

    // ── Response helpers ───────────────────────────────────────────────────

    private HttpResponseMessage CreateErrorResponse(string message, int statusCode)
    {
        var error = new JObject
        {
            ["error"] = new JObject
            {
                ["message"] = message,
                ["statusCode"] = statusCode
            }
        };
        return new HttpResponseMessage((HttpStatusCode)statusCode)
        {
            Content = new StringContent(error.ToString(), Encoding.UTF8, "application/json")
        };
    }

    private HttpResponseMessage CreateJsonRpcSuccessResponse(JToken id, JObject result)
    {
        var response = new JObject
        {
            ["jsonrpc"] = "2.0",
            ["result"] = result,
            ["id"] = id
        };
        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(response.ToString(), Encoding.UTF8, "application/json")
        };
    }

    private HttpResponseMessage CreateJsonRpcErrorResponse(JToken id, int code, string message, string data = null)
    {
        var error = new JObject { ["code"] = code, ["message"] = message };
        if (data != null) error["data"] = data;

        var response = new JObject
        {
            ["jsonrpc"] = "2.0",
            ["error"] = error,
            ["id"] = id
        };
        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(response.ToString(), Encoding.UTF8, "application/json")
        };
    }

    // ── Telemetry (optional) ───────────────────────────────────────────────

    private async Task LogToAppInsightsAsync(string eventName, IDictionary<string, string> properties = null)
    {
        if (!APP_INSIGHTS_ENABLED || string.IsNullOrEmpty(APP_INSIGHTS_KEY) || APP_INSIGHTS_KEY.Contains("INSERT_YOUR"))
        {
            return;
        }

        try
        {
            var telemetryData = new JObject
            {
                ["name"] = "Microsoft.ApplicationInsights.Event",
                ["time"] = DateTime.UtcNow.ToString("o"),
                ["iKey"] = APP_INSIGHTS_KEY,
                ["data"] = new JObject
                {
                    ["baseType"] = "EventData",
                    ["baseData"] = new JObject
                    {
                        ["ver"] = 2,
                        ["name"] = eventName,
                        ["properties"] = JObject.FromObject(properties ?? new Dictionary<string, string>())
                    }
                }
            };

            var request = new HttpRequestMessage(HttpMethod.Post, APP_INSIGHTS_ENDPOINT)
            {
                Content = new StringContent(telemetryData.ToString(Newtonsoft.Json.Formatting.None), Encoding.UTF8, "application/json")
            };

            await this.Context.SendAsync(request, this.CancellationToken).ConfigureAwait(false);
        }
        catch
        {
            // Silent fail for telemetry.
        }
    }
}
