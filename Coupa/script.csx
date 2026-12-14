using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

public class Script : ScriptBase
{
    // Application Insights connection string
    // Format: InstrumentationKey=YOUR-KEY;IngestionEndpoint=https://REGION.in.applicationinsights.azure.com/;LiveEndpoint=https://REGION.livediagnostics.monitor.azure.com/
    // Leave empty to disable telemetry
    private const string APP_INSIGHTS_CONNECTION_STRING = "";
    
    private const string SERVER_NAME = "coupa-mcp";
    private const string SERVER_VERSION = "2.0.0";
    private const string PROTOCOL_VERSION = "2025-11-25";

    private const int DEFAULT_LIST_LIMIT = 25;
    private const int MAX_RESULT_CHARS = 80000;

    // Reference data resources exposed through the generic reference data tools.
    // Actions: L = list, G = get, C = create, U = update.
    private class ResourceInfo
    {
        public string Path;
        public string Title;
        public string Actions;
        public string Filters;
        public string CreateNotes;
    }

    private static readonly Dictionary<string, ResourceInfo> REFERENCE_DATA = new Dictionary<string, ResourceInfo>
    {
        { "accounts", new ResourceInfo { Path = "/api/accounts", Title = "Accounts", Actions = "LGCU",
            Filters = "name, code, active, account-type[name]",
            CreateNotes = "account-type (name or id of an existing chart of accounts) plus either segment-1..segment-N values or code" } },
        { "account_types", new ResourceInfo { Path = "/api/account_types", Title = "Account types (charts of accounts)", Actions = "LGC",
            Filters = "name, active", CreateNotes = "name, currency {code}" } },
        { "account_validation_rules", new ResourceInfo { Path = "/api/account_validation_rules", Title = "Account validation rules", Actions = "LGCU",
            Filters = "name, active", CreateNotes = "name, error-message, account-type; segment-N-condition/min/max for the segments to validate" } },
        { "addresses", new ResourceInfo { Path = "/api/addresses", Title = "Addresses", Actions = "LGCU",
            Filters = "name, city, postal-code, location-code, active", CreateNotes = "street1, city, postal-code, country {code}" } },
        { "announcements", new ResourceInfo { Path = "/api/announcements", Title = "Announcements", Actions = "LG",
            Filters = "(none specific; use updated-at[gt_or_eq])", CreateNotes = "" } },
        { "budget_lines", new ResourceInfo { Path = "/api/budget_lines", Title = "Budget lines", Actions = "LGCU",
            Filters = "description", CreateNotes = "period (name or id of an existing budget period), amount, and the account segments" } },
        { "business_entities", new ResourceInfo { Path = "/api/business_entities", Title = "Business entities", Actions = "LGCU",
            Filters = "name, display-name, status, type", CreateNotes = "name" } },
        { "business_groups", new ResourceInfo { Path = "/api/business_groups", Title = "Content (business) groups", Actions = "LGCU",
            Filters = "name", CreateNotes = "name" } },
        { "currencies", new ResourceInfo { Path = "/api/currencies", Title = "Currencies", Actions = "LG",
            Filters = "code, enabled-flag", CreateNotes = "" } },
        { "data_file_sources", new ResourceInfo { Path = "/api/data_file_sources", Title = "Data file sources", Actions = "LG",
            Filters = "status", CreateNotes = "" } },
        { "departments", new ResourceInfo { Path = "/api/departments", Title = "Departments", Actions = "LGCU",
            Filters = "name, active", CreateNotes = "name" } },
        { "exchange_rates", new ResourceInfo { Path = "/api/exchange_rates", Title = "Exchange rates", Actions = "LGCU",
            Filters = "from-currency[code], to-currency[code]", CreateNotes = "from-currency {code}, to-currency {code}, rate, rate-date" } },
        { "financial_counterparties", new ResourceInfo { Path = "/api/financial_counterparties", Title = "Financial counterparties", Actions = "LGCU",
            Filters = "name, abbreviation, active", CreateNotes = "name, abbreviation" } },
        { "items", new ResourceInfo { Path = "/api/items", Title = "Catalog items", Actions = "LGCU",
            Filters = "name, item-number, active", CreateNotes = "name, description, uom {code}, and the manufacturer, pack and weight fields your instance requires" } },
        { "lookup_values", new ResourceInfo { Path = "/api/lookup_values", Title = "Lookup values", Actions = "LGCU",
            Filters = "name, active, lookup[name], external-ref-code, external-ref-num", CreateNotes = "name, lookup (name or id of an existing lookup)" } },
        { "matching_allocations", new ResourceInfo { Path = "/api/matching_allocations", Title = "Invoice matching allocations", Actions = "L",
            Filters = "invoice_line_id, invoice_line[invoice_header_id][in] (one is required; the in operator takes comma-separated invoice header IDs)", CreateNotes = "" } },
        { "payment_terms", new ResourceInfo { Path = "/api/payment_terms", Title = "Payment terms", Actions = "LGCU",
            Filters = "code, active", CreateNotes = "code, days-for-net-payment, days-for-discount-payment" } },
        { "projects", new ResourceInfo { Path = "/api/projects", Title = "Projects", Actions = "LGCU",
            Filters = "name, active, status", CreateNotes = "name" } },
        { "shipping_terms", new ResourceInfo { Path = "/api/shipping_terms", Title = "Shipping terms", Actions = "LGCU",
            Filters = "code, active", CreateNotes = "code" } },
        { "supplier_information", new ResourceInfo { Path = "/api/supplier_information", Title = "Supplier information (supplier onboarding records)", Actions = "LGCU",
            Filters = "name, status", CreateNotes = "name, status" } },
        { "supplier_information_sites", new ResourceInfo { Path = "/api/supplier_information_sites", Title = "Supplier information sites", Actions = "LGCU",
            Filters = "code, name, supplier_information_id", CreateNotes = "code, name, supplier_information_id" } },
        { "suppliers", new ResourceInfo { Path = "/api/suppliers", Title = "Suppliers", Actions = "LGCU",
            Filters = "name, number, status, display-name, duns, tax-id", CreateNotes = "name, invoice-matching-level, payment-method" } },
        { "tasks", new ResourceInfo { Path = "/api/tasks", Title = "Tasks", Actions = "LGCU",
            Filters = "status, title", CreateNotes = "title, owner {login} and the linkable-type/linkable-id the task belongs to" } },
        { "tax_registrations", new ResourceInfo { Path = "/api/tax_registrations", Title = "Tax registrations", Actions = "LGCU",
            Filters = "number, active", CreateNotes = "number, country {code}" } },
        { "users", new ResourceInfo { Path = "/api/users", Title = "Users", Actions = "LGCU",
            Filters = "login, email, active, employee-number", CreateNotes = "login, email, firstname, lastname, default-currency {code}, default-locale" } }
    };

    private const string QUERY_OPERATORS = "Coupa filters use field=value or field[operator]=value. Operators: contains, starts_with, ends_with, blank (true/false), gt, lt, gt_or_eq, lt_or_eq, not_eq, in (comma-separated). Date values use YYYY-MM-DDTHH:MM:SS+HH:MM. Nested fields use brackets, for example supplier[name].";

    public override async Task<HttpResponseMessage> ExecuteAsync()
    {
        var correlationId = Guid.NewGuid().ToString();
        var startTime = DateTime.UtcNow;

        // Every operation other than InvokeMCP is a REST passthrough that sets the Accept header Coupa requires
        if (!string.Equals(this.Context.OperationId, "InvokeMCP", StringComparison.OrdinalIgnoreCase))
        {
            await LogToAppInsights("RestOperation", new { CorrelationId = correlationId, OperationId = this.Context.OperationId });
            return await HandleRestPassthroughAsync().ConfigureAwait(false);
        }

        // MCP handler (InvokeMCP)
        try
        {
            var body = await this.Context.Request.Content.ReadAsStringAsync().ConfigureAwait(false);
            var request = JObject.Parse(body);

            var method = request["method"]?.ToString();
            var id = request["id"];
            var @params = request["params"] as JObject ?? new JObject();

            await LogToAppInsights("McpRequest", new { CorrelationId = correlationId, Method = method });

            switch (method)
            {
                case "initialize":
                    return HandleInitialize(id);
                case "initialized":
                case "notifications/initialized":
                case "notifications/cancelled":
                    return CreateJsonRpcSuccess(new JObject(), id);
                case "tools/list":
                    return HandleToolsList(id);
                case "tools/call":
                    return await HandleToolsCall(@params, id).ConfigureAwait(false);
                case "resources/list":
                    return CreateJsonRpcSuccess(new JObject { ["resources"] = new JArray() }, id);
                case "prompts/list":
                    return CreateJsonRpcSuccess(new JObject { ["prompts"] = new JArray() }, id);
                case "ping":
                    return CreateJsonRpcSuccess(new JObject(), id);
                default:
                    return CreateJsonRpcError(id, -32601, "Method not found", method);
            }
        }
        catch (JsonException ex)
        {
            await LogToAppInsights("McpError", new { CorrelationId = correlationId, ErrorType = "ParseError", Error = ex.Message });
            return CreateJsonRpcError(null, -32700, "Parse error", ex.Message);
        }
        catch (Exception ex)
        {
            await LogToAppInsights("McpError", new { CorrelationId = correlationId, ErrorType = ex.GetType().Name, Error = ex.Message });
            return CreateJsonRpcError(null, -32603, "Internal error", ex.Message);
        }
        finally
        {
            var duration = DateTime.UtcNow - startTime;
            await LogToAppInsights("RequestCompleted", new { CorrelationId = correlationId, DurationMs = duration.TotalMilliseconds });
        }
    }

    // ── REST Passthrough ─────────────────────────────────────────────────

    private async Task<HttpResponseMessage> HandleRestPassthroughAsync()
    {
        this.Context.Request.Headers.Accept.Clear();
        this.Context.Request.Headers.Accept.Add(
            new System.Net.Http.Headers.MediaTypeWithQualityHeaderValue("application/json"));

        if (this.Context.Request.Content != null)
        {
            var contentType = this.Context.Request.Content.Headers.ContentType;
            if (contentType == null || string.IsNullOrEmpty(contentType.MediaType))
            {
                this.Context.Request.Content.Headers.ContentType =
                    new System.Net.Http.Headers.MediaTypeHeaderValue("application/json");
            }
        }

        return await this.Context.SendAsync(this.Context.Request, this.CancellationToken)
            .ConfigureAwait(false);
    }

    // ── Initialize ───────────────────────────────────────────────────────

    private HttpResponseMessage HandleInitialize(JToken id)
    {
        var result = new JObject
        {
            ["protocolVersion"] = PROTOCOL_VERSION,
            ["capabilities"] = new JObject
            {
                ["tools"] = new JObject { ["listChanged"] = false }
            },
            ["serverInfo"] = new JObject
            {
                ["name"] = SERVER_NAME,
                ["version"] = SERVER_VERSION,
                ["title"] = "Coupa Procurement MCP",
                ["description"] = "Purchase orders, invoices, requisitions, suppliers, contracts, and other procurement operations for the Coupa platform"
            }
        };
        return CreateJsonRpcSuccess(result, id);
    }

    // ── Tools List ───────────────────────────────────────────────────────

    private HttpResponseMessage HandleToolsList(JToken id)
    {
        var tools = new JArray
        {
            Tool("list_purchase_orders",
                "Query purchase orders in Coupa. Returns PO number, status, supplier, total, and line items. Use query parameters to filter by status, supplier name, PO number, or updated date.",
                Props(
                    P("status", "string", "Filter by PO status: draft, issued, closed, cancelled, buyer_hold, supplier_hold"),
                    P("po_number", "string", "Filter by PO number"),
                    P("supplier_name", "string", "Filter by supplier name"),
                    P("updated_after", "string", "Filter by updated date (YYYY-MM-DDTHH:MM:SSZ)"),
                    P("limit", "integer", "Max records to return (default 50)"),
                    P("offset", "integer", "Starting record offset for pagination")
                )),

            Tool("get_purchase_order",
                "Get a specific purchase order by ID. Returns full PO details including all line items, supplier info, status, and totals.",
                Props(P("id", "integer", "Purchase order ID")),
                "id"),

            Tool("list_invoices",
                "Query invoices in Coupa. Returns invoice number, date, status, supplier, and totals. Use query parameters to filter.",
                Props(
                    P("status", "string", "Filter by status: draft, pending_approval, approved, voided, disputed, pending_receipt, rejected, on_hold"),
                    P("invoice_number", "string", "Filter by invoice number"),
                    P("supplier_name", "string", "Filter by supplier name"),
                    P("updated_after", "string", "Filter by updated date (YYYY-MM-DDTHH:MM:SSZ)"),
                    P("limit", "integer", "Max records to return (default 50)"),
                    P("offset", "integer", "Starting record offset")
                )),

            Tool("get_invoice",
                "Get a specific invoice by ID. Returns full invoice details including line items, supplier, payment terms, and tax information.",
                Props(P("id", "integer", "Invoice ID")),
                "id"),

            Tool("list_requisitions",
                "Query requisitions in Coupa. Returns status, requester, lines, and totals.",
                Props(
                    P("status", "string", "Filter by status: draft, pending_buyer_action, pending_approval, approved, ordered, partially_received, received, abandoned"),
                    P("updated_after", "string", "Filter by updated date"),
                    P("limit", "integer", "Max records to return"),
                    P("offset", "integer", "Starting record offset")
                )),

            Tool("get_requisition",
                "Get a specific requisition by ID with full details including all lines.",
                Props(P("id", "integer", "Requisition ID")),
                "id"),

            Tool("list_suppliers",
                "Query suppliers in Coupa. Returns name, number, status, payment method, and contact info.",
                Props(
                    P("name", "string", "Filter by supplier name"),
                    P("status", "string", "Filter by status: active, inactive, draft"),
                    P("limit", "integer", "Max records to return"),
                    P("offset", "integer", "Starting record offset")
                )),

            Tool("get_supplier",
                "Get a specific supplier by ID with full details.",
                Props(P("id", "integer", "Supplier ID")),
                "id"),

            Tool("list_approvals",
                "Query pending approvals. Returns approval status, type of object being approved, and approver info.",
                Props(
                    P("status", "string", "Filter by status: pending_approval, approved, rejected"),
                    P("approvable_type", "string", "Filter by type of object being approved"),
                    P("limit", "integer", "Max records to return"),
                    P("offset", "integer", "Starting record offset")
                )),

            Tool("list_contracts",
                "Query contracts in Coupa. Returns contract name, number, status, dates, and supplier.",
                Props(
                    P("status", "string", "Filter by contract status"),
                    P("updated_after", "string", "Filter by updated date"),
                    P("limit", "integer", "Max records to return"),
                    P("offset", "integer", "Starting record offset")
                )),

            Tool("get_contract",
                "Get a specific contract by ID with full details.",
                Props(P("id", "integer", "Contract ID")),
                "id"),

            Tool("list_users",
                "Query users in Coupa. Returns user login, email, name, and active status.",
                Props(
                    P("email", "string", "Filter by email"),
                    P("login", "string", "Filter by login name"),
                    P("active", "boolean", "Filter by active status"),
                    P("limit", "integer", "Max records to return"),
                    P("offset", "integer", "Starting record offset")
                )),

            Tool("list_expense_reports",
                "Query expense reports in Coupa.",
                Props(
                    P("status", "string", "Filter by status"),
                    P("updated_after", "string", "Filter by updated date"),
                    P("limit", "integer", "Max records to return"),
                    P("offset", "integer", "Starting record offset")
                )),

            Tool("describe_reference_data",
                "Describe the Coupa reference data resources this server can query or change: each resource's supported actions, filter fields and the fields needed to create a record. Call this first when you are unsure which resource or filter to use. " + QUERY_OPERATORS,
                Props(P("resource", "string", "Optional resource name to describe. Omit to list every resource."))),

            Tool("list_reference_data",
                "Query a Coupa reference data resource (accounts, account types, addresses, budget lines, currencies, departments, exchange rates, items, lookup values, payment terms, projects, shipping terms, suppliers, supplier information, tasks, tax registrations, users and more). Returns up to 50 records. " + QUERY_OPERATORS,
                Props(
                    PEnum("resource", "Reference data resource to query.", ListResources("L")),
                    PArr("filters", "Filters as field=value strings, for example [\"name[contains]=Acme\",\"active=true\"]."),
                    P("limit", "integer", "Max records to return (default 25, maximum 50)"),
                    P("offset", "integer", "Starting record offset for pagination"),
                    P("order_by", "string", "Field to sort by, for example updated-at"),
                    PEnum("dir", "Sort direction.", new[] { "asc", "desc" }),
                    PArr("fields", "Fields to return, for example [\"id\",\"name\",\"active\"]. Use this to keep responses small.")
                ),
                "resource"),

            Tool("get_reference_data",
                "Get one Coupa reference data record by ID.",
                Props(
                    PEnum("resource", "Reference data resource.", ListResources("G")),
                    P("id", "integer", "Record ID"),
                    PArr("fields", "Fields to return, for example [\"id\",\"name\"].")
                ),
                "resource", "id"),

            Tool("create_reference_data",
                "Create a Coupa reference data record. This changes data in Coupa: confirm the details with the user first. Call describe_reference_data to see the fields a resource needs. Coupa does not allow deleting reference data.",
                Props(
                    PEnum("resource", "Reference data resource.", ListResources("C")),
                    PObj("data", "Record fields using Coupa field names, for example {\"name\":\"Facilities\"}. Reference fields take an object such as {\"code\":\"USD\"}."),
                    PEnum("return_object", "How much of the saved record to return (default limited).", new[] { "limited", "shallow", "none" })
                ),
                "resource", "data"),

            Tool("update_reference_data",
                "Update a Coupa reference data record. This changes data in Coupa: confirm the change with the user first. Send only the fields to change. Set active to false to inactivate a record where supported.",
                Props(
                    PEnum("resource", "Reference data resource.", ListResources("U")),
                    P("id", "integer", "Record ID"),
                    PObj("data", "Fields to change using Coupa field names, for example {\"active\":false}."),
                    PEnum("return_object", "How much of the saved record to return (default limited).", new[] { "limited", "shallow", "none" })
                ),
                "resource", "id", "data")
        };

        foreach (JObject tool in tools)
        {
            var name = tool["name"].ToString();
            var readOnly = !(name.StartsWith("create_") || name.StartsWith("update_"));
            var annotations = new JObject { ["readOnlyHint"] = readOnly };
            if (!readOnly)
            {
                annotations["destructiveHint"] = name.StartsWith("update_");
                annotations["idempotentHint"] = name.StartsWith("update_");
            }
            annotations["openWorldHint"] = false;
            tool["annotations"] = annotations;
        }

        return CreateJsonRpcSuccess(new JObject { ["tools"] = tools }, id);
    }

    // ── Tools Call ───────────────────────────────────────────────────────

    private async Task<HttpResponseMessage> HandleToolsCall(JObject @params, JToken id)
    {
        var toolName = @params["name"]?.ToString();
        var args = @params["arguments"] as JObject ?? new JObject();

        if (string.IsNullOrWhiteSpace(toolName))
            return CreateJsonRpcError(id, -32602, "Tool name required");

        try
        {
            JToken result;
            switch (toolName)
            {
                case "list_purchase_orders":
                    result = await QueryResourceAsync("/api/purchase_orders", args, "status", "po-number", "supplier[name]");
                    break;
                case "get_purchase_order":
                    result = await GetResourceAsync("/api/purchase_orders", args);
                    break;
                case "list_invoices":
                    result = await QueryResourceAsync("/api/invoices", args, "status", "invoice-number", "supplier[name]");
                    break;
                case "get_invoice":
                    result = await GetResourceAsync("/api/invoices", args);
                    break;
                case "list_requisitions":
                    result = await QueryResourceAsync("/api/requisitions", args, "status");
                    break;
                case "get_requisition":
                    result = await GetResourceAsync("/api/requisitions", args);
                    break;
                case "list_suppliers":
                    result = await QueryResourceAsync("/api/suppliers", args, "name", "status");
                    break;
                case "get_supplier":
                    result = await GetResourceAsync("/api/suppliers", args);
                    break;
                case "list_approvals":
                    result = await QueryResourceAsync("/api/approvals", args, "status", "approvable-type");
                    break;
                case "list_contracts":
                    result = await QueryResourceAsync("/api/contracts", args, "status");
                    break;
                case "get_contract":
                    result = await GetResourceAsync("/api/contracts", args);
                    break;
                case "list_users":
                    result = await QueryResourceAsync("/api/users", args, "email", "login", "active");
                    break;
                case "list_expense_reports":
                    result = await QueryResourceAsync("/api/expense_reports", args, "status");
                    break;
                case "describe_reference_data":
                    result = DescribeReferenceData(args["resource"]?.ToString());
                    break;
                case "list_reference_data":
                    result = await ListReferenceDataAsync(args);
                    break;
                case "get_reference_data":
                    result = await GetReferenceDataAsync(args);
                    break;
                case "create_reference_data":
                    result = await WriteReferenceDataAsync(args, false);
                    break;
                case "update_reference_data":
                    result = await WriteReferenceDataAsync(args, true);
                    break;
                default:
                    return CreateToolResult($"Unknown tool: {toolName}", true, id);
            }

            var text = result.ToString(Newtonsoft.Json.Formatting.Indented);
            if (text.Length > MAX_RESULT_CHARS)
                text = text.Substring(0, MAX_RESULT_CHARS) + "\n... truncated. Use fields, filters, limit and offset to request less data.";

            return CreateToolResult(text, false, id);
        }
        catch (Exception ex)
        {
            return CreateToolResult($"Tool execution failed: {ex.Message}", true, id);
        }
    }

    // ── Reference Data Tools ─────────────────────────────────────────────

    private static string[] ListResources(string action)
    {
        return REFERENCE_DATA.Where(kv => kv.Value.Actions.Contains(action)).Select(kv => kv.Key).OrderBy(k => k).ToArray();
    }

    private static ResourceInfo RequireResource(string resource, string action)
    {
        ResourceInfo info;
        if (string.IsNullOrWhiteSpace(resource) || !REFERENCE_DATA.TryGetValue(resource.Trim().ToLowerInvariant(), out info))
            throw new ArgumentException($"Unknown resource '{resource}'. Call describe_reference_data to see the available resources.");
        if (!info.Actions.Contains(action))
            throw new ArgumentException($"Resource '{resource}' does not support this action through the API.");
        return info;
    }

    private static JToken DescribeReferenceData(string resource)
    {
        Func<string, JObject> describe = key =>
        {
            var info = REFERENCE_DATA[key];
            var actions = new JArray();
            if (info.Actions.Contains("L")) actions.Add("list");
            if (info.Actions.Contains("G")) actions.Add("get");
            if (info.Actions.Contains("C")) actions.Add("create");
            if (info.Actions.Contains("U")) actions.Add("update");
            var o = new JObject
            {
                ["resource"] = key,
                ["title"] = info.Title,
                ["actions"] = actions,
                ["filters"] = info.Filters
            };
            if (!string.IsNullOrEmpty(info.CreateNotes)) o["createNeeds"] = info.CreateNotes;
            return o;
        };

        if (!string.IsNullOrWhiteSpace(resource))
        {
            var key = resource.Trim().ToLowerInvariant();
            if (!REFERENCE_DATA.ContainsKey(key))
                throw new ArgumentException($"Unknown resource '{resource}'.");
            var one = describe(key);
            one["queryOperators"] = QUERY_OPERATORS;
            return one;
        }

        var list = new JArray();
        foreach (var key in REFERENCE_DATA.Keys.OrderBy(k => k)) list.Add(describe(key));
        return new JObject { ["queryOperators"] = QUERY_OPERATORS, ["resources"] = list };
    }

    private async Task<JToken> ListReferenceDataAsync(JObject args)
    {
        var info = RequireResource(args["resource"]?.ToString(), "L");
        var query = new List<string>();

        var limit = args["limit"]?.ToString();
        int limitValue;
        if (!int.TryParse(limit, out limitValue) || limitValue < 1) limitValue = DEFAULT_LIST_LIMIT;
        query.Add("limit=" + Math.Min(limitValue, 50));

        var offset = args["offset"]?.ToString();
        if (!string.IsNullOrEmpty(offset)) query.Add("offset=" + Uri.EscapeDataString(offset));

        var orderBy = args["order_by"]?.ToString();
        if (!string.IsNullOrEmpty(orderBy))
        {
            RequireSafeKey(orderBy);
            query.Add("order_by=" + Uri.EscapeDataString(orderBy));
        }

        var dir = args["dir"]?.ToString();
        if (!string.IsNullOrEmpty(dir))
        {
            if (dir != "asc" && dir != "desc") throw new ArgumentException("dir must be asc or desc.");
            query.Add("dir=" + dir);
        }

        var fields = FieldsQuery(args["fields"]);
        if (fields != null) query.Add(fields);

        var filters = args["filters"] as JArray;
        if (filters != null)
        {
            foreach (var filter in filters)
            {
                var text = filter?.ToString() ?? "";
                var eq = text.IndexOf('=');
                if (eq < 1) throw new ArgumentException($"Filter '{text}' must look like field=value.");
                var key = text.Substring(0, eq).Trim();
                RequireSafeKey(key);
                query.Add(Uri.EscapeDataString(key) + "=" + Uri.EscapeDataString(text.Substring(eq + 1).Trim()));
            }
        }

        return await SendGetAsync(info.Path + "?" + string.Join("&", query));
    }

    private async Task<JToken> GetReferenceDataAsync(JObject args)
    {
        var info = RequireResource(args["resource"]?.ToString(), "G");
        var idValue = args["id"]?.ToString();
        if (string.IsNullOrWhiteSpace(idValue)) throw new ArgumentException("'id' is required");

        var url = $"{info.Path}/{Uri.EscapeDataString(idValue)}";
        var fields = FieldsQuery(args["fields"]);
        if (fields != null) url += "?" + fields;
        return await SendGetAsync(url);
    }

    private async Task<JToken> WriteReferenceDataAsync(JObject args, bool update)
    {
        var info = RequireResource(args["resource"]?.ToString(), update ? "U" : "C");
        var data = args["data"] as JObject;
        if (data == null || !data.HasValues) throw new ArgumentException("'data' must be an object with at least one field.");

        var url = info.Path;
        if (update)
        {
            var idValue = args["id"]?.ToString();
            if (string.IsNullOrWhiteSpace(idValue)) throw new ArgumentException("'id' is required");
            url += "/" + Uri.EscapeDataString(idValue);
        }

        var returnObject = args["return_object"]?.ToString();
        if (string.IsNullOrEmpty(returnObject)) returnObject = "limited";
        if (returnObject != "limited" && returnObject != "shallow" && returnObject != "none")
            throw new ArgumentException("return_object must be limited, shallow or none.");
        url += "?return_object=" + returnObject;

        return await SendWriteAsync(update ? HttpMethod.Put : HttpMethod.Post, url, data);
    }

    private static void RequireSafeKey(string key)
    {
        if (!System.Text.RegularExpressions.Regex.IsMatch(key, @"^[A-Za-z0-9_\-]+(\[[A-Za-z0-9_\-]+\])*$"))
            throw new ArgumentException($"'{key}' is not a valid Coupa field name.");
    }

    private static string FieldsQuery(JToken fields)
    {
        if (fields == null || fields.Type == JTokenType.Null) return null;
        string json;
        var arr = fields as JArray;
        if (arr != null)
        {
            if (arr.Count == 0) return null;
            foreach (var f in arr) RequireSafeKey(f.ToString());
            json = arr.ToString(Newtonsoft.Json.Formatting.None);
        }
        else
        {
            json = fields.ToString().Trim();
            if (json.Length == 0) return null;
            if (!json.StartsWith("[")) json = new JArray(json.Split(',').Select(s => s.Trim())).ToString(Newtonsoft.Json.Formatting.None);
        }
        return "fields=" + Uri.EscapeDataString(json);
    }

    // ── Resource Helpers ─────────────────────────────────────────────────

    private async Task<JToken> QueryResourceAsync(string basePath, JObject args, params string[] filterFields)
    {
        var queryParams = new List<string>();

        var limit = args["limit"]?.ToString();
        if (!string.IsNullOrEmpty(limit))
            queryParams.Add($"limit={Uri.EscapeDataString(limit)}");

        var offset = args["offset"]?.ToString();
        if (!string.IsNullOrEmpty(offset))
            queryParams.Add($"offset={Uri.EscapeDataString(offset)}");

        var updatedAfter = args["updated_after"]?.ToString();
        if (!string.IsNullOrEmpty(updatedAfter))
            queryParams.Add($"updated-at[gt_or_eq]={Uri.EscapeDataString(updatedAfter)}");

        var argMappings = new Dictionary<string, string>
        {
            { "status", "status" },
            { "name", "name" },
            { "po_number", "po-number" },
            { "po-number", "po-number" },
            { "supplier_name", "supplier[name]" },
            { "supplier[name]", "supplier[name]" },
            { "invoice_number", "invoice-number" },
            { "invoice-number", "invoice-number" },
            { "approvable_type", "approvable-type" },
            { "approvable-type", "approvable-type" },
            { "email", "email" },
            { "login", "login" },
            { "active", "active" }
        };

        foreach (var field in filterFields)
        {
            var snakeField = field.Replace("-", "_").Replace("[", "_").Replace("]", "");
            var value = args[snakeField]?.ToString() ?? args[field]?.ToString();
            if (!string.IsNullOrEmpty(value))
            {
                var queryField = argMappings.ContainsKey(field) ? argMappings[field] : field;
                queryParams.Add($"{Uri.EscapeDataString(queryField)}={Uri.EscapeDataString(value)}");
            }
        }

        var url = basePath;
        if (queryParams.Count > 0)
            url += "?" + string.Join("&", queryParams);

        return await SendGetAsync(url);
    }

    private async Task<JToken> GetResourceAsync(string basePath, JObject args)
    {
        var idValue = args["id"]?.ToString();
        if (string.IsNullOrWhiteSpace(idValue))
            throw new ArgumentException("'id' is required");

        return await SendGetAsync($"{basePath}/{Uri.EscapeDataString(idValue)}");
    }

    // ── HTTP Helpers ─────────────────────────────────────────────────────

    private async Task<JToken> SendGetAsync(string path)
    {
        return await SendCoupaAsync(HttpMethod.Get, path, null);
    }

    private async Task<JToken> SendWriteAsync(HttpMethod method, string path, JObject body)
    {
        return await SendCoupaAsync(method, path, body);
    }

    private async Task<JToken> SendCoupaAsync(HttpMethod method, string path, JObject body)
    {
        var baseUrl = this.Context.Request.RequestUri.GetLeftPart(UriPartial.Authority);
        var request = new HttpRequestMessage(method, $"{baseUrl}{path}");

        if (this.Context.Request.Headers.Authorization != null)
            request.Headers.Authorization = this.Context.Request.Headers.Authorization;

        request.Headers.Accept.Add(
            new System.Net.Http.Headers.MediaTypeWithQualityHeaderValue("application/json"));

        if (body != null)
        {
            request.Content = new StringContent(body.ToString(Newtonsoft.Json.Formatting.None), Encoding.UTF8);
            // Coupa requires the content type to match the Accept header exactly
            request.Content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/json");
        }

        var response = await this.Context.SendAsync(request, this.CancellationToken).ConfigureAwait(false);
        var content = await response.Content.ReadAsStringAsync().ConfigureAwait(false);

        if (!response.IsSuccessStatusCode)
            throw new Exception($"Coupa API error ({(int)response.StatusCode}): {content}");

        if (string.IsNullOrWhiteSpace(content))
            return new JObject { ["status"] = "no_data", ["statusCode"] = (int)response.StatusCode };

        try { return JToken.Parse(content); }
        catch { return new JObject { ["text"] = content }; }
    }

    // ── JSON-RPC Helpers ─────────────────────────────────────────────────

    private HttpResponseMessage CreateJsonRpcSuccess(JObject result, JToken id)
    {
        var response = new JObject
        {
            ["jsonrpc"] = "2.0",
            ["result"] = result,
            ["id"] = id
        };
        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(response.ToString(Newtonsoft.Json.Formatting.None), Encoding.UTF8, "application/json")
        };
    }

    private HttpResponseMessage CreateJsonRpcError(JToken id, int code, string message, string data = null)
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
            Content = new StringContent(response.ToString(Newtonsoft.Json.Formatting.None), Encoding.UTF8, "application/json")
        };
    }

    private HttpResponseMessage CreateToolResult(string text, bool isError, JToken id)
    {
        var result = new JObject
        {
            ["content"] = new JArray
            {
                new JObject { ["type"] = "text", ["text"] = text }
            },
            ["isError"] = isError
        };
        return CreateJsonRpcSuccess(result, id);
    }

    // ── Tool Definition Helpers ──────────────────────────────────────────

    private static JObject Tool(string name, string description, JObject properties, params string[] required)
    {
        var schema = new JObject { ["type"] = "object", ["properties"] = properties };
        if (required != null && required.Length > 0)
            schema["required"] = new JArray(required);
        return new JObject
        {
            ["name"] = name,
            ["description"] = description,
            ["inputSchema"] = schema
        };
    }

    private static JObject Props(params JProperty[] props)
    {
        var obj = new JObject();
        foreach (var p in props) obj.Add(p);
        return obj;
    }

    private static JProperty P(string name, string type, string description)
    {
        var prop = new JObject { ["type"] = type, ["description"] = description };
        return new JProperty(name, prop);
    }

    private static JProperty PEnum(string name, string description, string[] values)
    {
        var prop = new JObject { ["type"] = "string", ["description"] = description, ["enum"] = new JArray(values) };
        return new JProperty(name, prop);
    }

    private static JProperty PArr(string name, string description)
    {
        var prop = new JObject
        {
            ["type"] = "array",
            ["description"] = description,
            ["items"] = new JObject { ["type"] = "string" }
        };
        return new JProperty(name, prop);
    }

    private static JProperty PObj(string name, string description)
    {
        var prop = new JObject { ["type"] = "object", ["description"] = description, ["additionalProperties"] = true };
        return new JProperty(name, prop);
    }

    // ── Application Insights ─────────────────────────────────────────────

    private async Task LogToAppInsights(string eventName, object properties)
    {
        try
        {
            var instrumentationKey = ExtractConnectionStringPart(APP_INSIGHTS_CONNECTION_STRING, "InstrumentationKey=");
            var ingestionEndpoint = ExtractConnectionStringPart(APP_INSIGHTS_CONNECTION_STRING, "IngestionEndpoint=")
                ?? "https://dc.services.visualstudio.com/";

            if (string.IsNullOrEmpty(instrumentationKey)) return;

            var propsDict = new Dictionary<string, string>();
            if (properties != null)
            {
                var propsJson = JsonConvert.SerializeObject(properties);
                var propsObj = JObject.Parse(propsJson);
                foreach (var prop in propsObj.Properties())
                    propsDict[prop.Name] = prop.Value?.ToString() ?? "";
            }

            var telemetry = new JObject
            {
                ["name"] = $"Microsoft.ApplicationInsights.{instrumentationKey.Replace("-", "")}.Event",
                ["time"] = DateTime.UtcNow.ToString("o"),
                ["iKey"] = instrumentationKey,
                ["data"] = new JObject
                {
                    ["baseType"] = "EventData",
                    ["baseData"] = new JObject
                    {
                        ["ver"] = 2,
                        ["name"] = eventName,
                        ["properties"] = JObject.FromObject(propsDict)
                    }
                }
            };

            var telemetryRequest = new HttpRequestMessage(HttpMethod.Post,
                new Uri(ingestionEndpoint.TrimEnd('/') + "/v2/track"))
            {
                Content = new StringContent(telemetry.ToString(Newtonsoft.Json.Formatting.None), Encoding.UTF8, "application/json")
            };

            await this.Context.SendAsync(telemetryRequest, this.CancellationToken).ConfigureAwait(false);
        }
        catch { }
    }

    private static string ExtractConnectionStringPart(string connectionString, string prefix)
    {
        if (string.IsNullOrEmpty(connectionString)) return null;
        foreach (var part in connectionString.Split(';'))
        {
            if (part.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                return part.Substring(prefix.Length);
        }
        return null;
    }
}
