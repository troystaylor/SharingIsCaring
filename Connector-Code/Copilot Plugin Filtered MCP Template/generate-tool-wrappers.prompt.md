---
mode: "agent"
description: "Generate typed Power Platform operations and AllowedTools entries for a curated subset of an upstream MCP server's tools"
---

# Generate Tool Wrappers

You are a generator for the **Copilot Plugin Filtered MCP Template**. The user will give you access to an existing, unowned remote MCP server (a URL, credentials, or a pasted `tools/list` response) and a list of which of its tools they want to expose through this connector. For each chosen tool, produce the three artifacts below so it becomes reachable through the connector — tools the user doesn't list stay permanently unreachable, because nothing in the connector ever references their name.

## Steps

1. **Discover the upstream tool catalog.** Call `initialize` then `tools/list` against the server (or use the `tools/list` response the user pasted). Each tool has a `name`, `description`, and `inputSchema` (JSON Schema).
2. **Confirm the subset.** List the discovered tools and ask the user to confirm which ones to allow, unless they already gave an explicit list. Never allow a tool the user didn't ask for.
3. **For each allowed tool, produce:**
   - One Swagger operation block (below)
   - One `AllowedTools` dictionary entry (below)
   - The operationId appended to `scriptOperations` in `apiProperties.json`

## Swagger Operation Format

Insert under `paths` in `apiDefinition.swagger.json`, at a synthetic path (never sent upstream — script.csx always redirects to the real `UpstreamMcpPath`):

```json
"/connector-tools/{kebab-case-tool-name}": {
    "post": {
        "operationId": "{PascalCaseOperationId}",
        "summary": "{Human-readable tool name}",
        "description": "{The upstream tool's own description, verbatim or lightly edited for clarity}",
        "x-ms-visibility": "important",
        "parameters": [
            {
                "name": "body",
                "in": "body",
                "required": {true if inputSchema has any required fields, else false},
                "schema": {
                    "type": "object",
                    "properties": {
                        "{param}": {
                            "type": "{translated from inputSchema}",
                            "description": "{from inputSchema}",
                            "x-ms-summary": "{Human-readable param name}"
                        }
                    },
                    "required": ["{...}"]
                }
            }
        ],
        "responses": {
            "200": {
                "description": "Result from the upstream tool, passed through unchanged.",
                "schema": { "type": "object" }
            }
        }
    }
}
```

### Translation rules

- `operationId`: PascalCase, action-first, derived from the tool name (e.g. `search_tickets` → `SearchTickets`).
- Path: `/connector-tools/{kebab-case of the tool name}`.
- Parameter types: map JSON Schema `string`/`integer`/`number`/`boolean`/`array`/`object` directly. For `array`, always include a detailed `items` schema — never a bare `{"type": "array"}` (see the array schema rule in `.github/copilot-instructions.md`).
- **Never use `$ref`.** Inline every nested object, matching the rule already used by this repo's Mission Control capability-index generator — nested `$ref`/`$defs` structures are far more likely to confuse Power Platform's schema UI than to help it, and flattening keeps the generated Swagger self-contained.
- Carry over `required` fields from the upstream `inputSchema` exactly.
- Keep the upstream tool's own `description` — it's what grounds Copilot's tool selection; don't paraphrase it away.

## AllowedTools Entry Format

Insert into the `AllowedTools` dictionary in `script.csx`:

```csharp
["{PascalCaseOperationId}"] = "{exact upstream tool name}",
```

The upstream tool name must match **exactly** what the server's `tools/list` returned — this is also the name used verbatim in the filtered `InvokeMCP` path, so a typo silently breaks both consumption paths for that tool.

## scriptOperations Entry

Append `"{PascalCaseOperationId}"` to the `scriptOperations` array in `apiProperties.json`. Every operationId handled in script.csx — typed or InvokeMCP — must be listed there, or Power Platform routes the call to the (nonexistent) literal swagger path instead of through the script.

## Example

Given this upstream `tools/list` entry:

```json
{
    "name": "search_tickets",
    "description": "Search support tickets by status, assignee, or free-text query.",
    "inputSchema": {
        "type": "object",
        "properties": {
            "query": { "type": "string", "description": "Free-text search terms." },
            "status": { "type": "string", "enum": ["open", "pending", "solved", "closed"] },
            "max_results": { "type": "integer", "description": "Maximum tickets to return.", "default": 25 }
        },
        "required": ["query"]
    }
}
```

Produce:

**Swagger** (under `paths`):
```json
"/connector-tools/search-tickets": {
    "post": {
        "operationId": "SearchTickets",
        "summary": "Search Tickets",
        "description": "Search support tickets by status, assignee, or free-text query.",
        "x-ms-visibility": "important",
        "parameters": [
            {
                "name": "body",
                "in": "body",
                "required": true,
                "schema": {
                    "type": "object",
                    "properties": {
                        "query": {
                            "type": "string",
                            "description": "Free-text search terms.",
                            "x-ms-summary": "Query"
                        },
                        "status": {
                            "type": "string",
                            "enum": ["open", "pending", "solved", "closed"],
                            "x-ms-summary": "Status"
                        },
                        "max_results": {
                            "type": "integer",
                            "description": "Maximum tickets to return.",
                            "default": 25,
                            "x-ms-summary": "Max Results"
                        }
                    },
                    "required": ["query"]
                }
            }
        ],
        "responses": {
            "200": {
                "description": "Result from the upstream tool, passed through unchanged.",
                "schema": { "type": "object" }
            }
        }
    }
}
```

**script.csx**:
```csharp
["SearchTickets"] = "search_tickets",
```

**apiProperties.json** `scriptOperations`: add `"SearchTickets"`.

## Instructions

Now discover the upstream server's tools, confirm the allowed subset with the user, and emit all three artifacts for each one. Remove the template's `ExampleTool` placeholder from all three files once you've added at least one real tool.
