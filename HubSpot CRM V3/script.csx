using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

// ╔══════════════════════════════════════════════════════════════════════════════╗
// ║  SECTION 1: CONNECTOR ENTRY POINT                                          ║
// ║                                                                            ║
// ║  Power Mission Control — MCP Orchestration Template                         ║
// ║                                                                            ║
// ║  Configure your server and mission control options. The framework auto-     ║
// ║  registers scan_{service}, launch_{service}, and sequence_{service}       ║
// ║  tools. You can also add custom tools via handler.AddTool().               ║
// ║                                                                            ║
// ║  Discovery modes:                                                          ║
// ║    Static   — embedded capability index, no external calls                 ║
// ║    Hybrid   — embedded index + live API describe endpoints for schemas     ║
// ║    McpChain — external MCP server for documentation search                 ║
// ╚══════════════════════════════════════════════════════════════════════════════╝

public class Script : ScriptBase
{
    // ── Server Configuration ─────────────────────────────────────────────

    /// <summary>
    /// Application Insights connection string (leave empty to disable telemetry).
    /// Format: InstrumentationKey=YOUR-KEY;IngestionEndpoint=https://REGION.in.applicationinsights.azure.com/;...
    /// </summary>
    private const string APP_INSIGHTS_CONNECTION_STRING = "";

    private static readonly McpServerOptions Options = new McpServerOptions
    {
        ServerInfo = new McpServerInfo
        {
            Name = "hubspot-crm-v3",
            Version = "3.0.0",
            Title = "HubSpot CRM V3 MCP Server",
            Description = "Work with HubSpot CRM objects: contacts, companies, deals, tickets, products, line items, quotes, discounts, fees, taxes, goal targets, feedback submissions, custom objects, owners, lists, imports, exports and associations."
        },

        // Preferred revision. Legacy clients (Copilot Studio) that open with
        // initialize are detected and served under legacy semantics automatically.
        ProtocolVersion = "2026-07-28",
        SupportedProtocolVersions = new List<string> { "2026-07-28", "2025-11-25", "2025-06-18" },

        Capabilities = new McpCapabilities
        {
            Tools = true,
            Resources = true,
            Prompts = true,
            Completions = true
            // Logging is deprecated as of 2026-07-28; leave off for new servers.
        },

        // Cache hints attached to list and read results (2026-07-28 CacheableResult).
        // The three mission control tools are stable, so the list TTL can be generous.
        ListCacheTtlMs = 900000,      // 15 minutes
        ListCacheScope = "public",
        ResourceCacheTtlMs = 60000,   // 1 minute
        ResourceCacheScope = "private",
        DiscoverCacheTtlMs = 3600000, // 1 hour

        Instructions = "Call scan_hubspot_crm first to find the operation you need, then launch_hubspot_crm to execute it. " +
            "Use sequence_hubspot_crm when several operations must run together. " +
            "Paginate by passing the returned nextAfter value as query_params.after. " +
            "Pass domain to scan to narrow results: companies, contacts, deals, discounts, feedback_submissions, fees, goal_targets, line_items, products, quotes, taxes, tickets, records, associations, lists, imports, exports, owners, pipelines, properties, schemas, cards, limits, object_library, object_tags, pipeline_rules, property_validations, task_series, deal_splits, forecast_types, calling, video_conferencing."
    };

    // ── Mission Control Configuration ─────────────────────────────────────

    private static readonly MissionControlOptions McOptions = new MissionControlOptions
    {
        // TODO: Set your service name (used in tool names: scan_myservice, launch_myservice)
        ServiceName = "hubspot_crm",

        // TODO: Set your API base URL
        BaseApiUrl = "https://api.hubapi.com",

        // Discovery mode: Static (embedded index), Hybrid (index + describe), McpChain (external MCP)
        DiscoveryMode = DiscoveryMode.Static,

        // Batch settings
        BatchMode = BatchMode.Sequential,
        MaxBatchSize = 20,

        // Pagination
        DefaultPageSize = 25,

        // Discovery cache (minutes)
        CacheExpiryMinutes = 10,

        // Describe cache for Hybrid mode (minutes)
        DescribeCacheTTL = 30,

        // Max results returned by discover
        MaxDiscoverResults = 5,

        // HubSpot paginates with limit/after, so skip the generic $top default
        AutoPageSize = false,

        // Response summarization (set false to disable)
        SummarizeResponses = true,
        MaxBodyLength = 500,
        MaxTextLength = 1000,

        // Default API version (optional, appended to URL if set)
        // DefaultApiVersion = "v1",

        // For Hybrid mode: describe endpoint pattern (use {resource} placeholder)
        // DescribeEndpointPattern = "/sobjects/{resource}/describe",

        // For McpChain mode:
        // McpChainEndpoint = "https://learn.microsoft.com/api/mcp",
        // McpChainToolName = "microsoft_docs_search",
        // McpChainQueryPrefix = "Microsoft Graph",
    };

    // ── Capability Index (Static / Hybrid modes) ─────────────────────────
    //
    //    Embed your capability index as a JSON array. Each entry describes
    //    one API operation the planner can scan for and execute.
    //
    //    Use the companion generate-capability-index.prompt.md to create
    //    this from API docs, Swagger files, or Postman collections.
    //

    private const string CAPABILITY_INDEX = @"[
        {""cid"":""list_companies"",""endpoint"":""/crm/objects/2026-09/companies"",""method"":""GET"",""outcome"":""List companies. Retrieve all companies, using query parameters to control the information that gets…"",""domain"":""companies"",""requiredParams"":[],""optionalParams"":[""after"",""archived"",""associations"",""limit"",""properties"",""propertiesWithHistory""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""after"":{""type"":""string"",""description"":""The paging cursor token of the last successfully read resource will be returned as the…""},""archived"":{""type"":""boolean"",""description"":""Whether to return only results that have been archived.""},""associations"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma separated list of object types to retrieve associated IDs for.""},""limit"":{""type"":""integer"",""description"":""The maximum number of results to display per page.""},""properties"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma separated list of the properties to be returned in the response.""},""propertiesWithHistory"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma separated list of the properties to be returned along with their history of previous values.""}}}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""create_company"",""endpoint"":""/crm/objects/2026-09/companies"",""method"":""POST"",""outcome"":""Create company. Create a single company. Include a properties object to define property values for the…"",""domain"":""companies"",""requiredParams"":[""associations"",""properties""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Is the input object used to create a new CRM object, containing the properties to be set and…"",""properties"":{""associations"":{""type"":""array"",""description"":""An array of associations that link this object to other objects."",""items"":{""type"":""object"",""description"":""Represents the associations for a specific object in HubSpot, detailing the types of associations…"",""properties"":{""to"":{""type"":""object"",""description"":""Contains the Id of a Public Object""},""types"":{""type"":""array"",""description"":""An array of association specifications, each detailing the type of association between the objects."",""items"":{""type"":""object"",""description"":""Defines the type, direction, and details of the relationship between two CRM objects.""}}},""required"":[""to"",""types""]}},""properties"":{""type"":""object"",""description"":""The company property values to set.""}},""required"":[""associations"",""properties""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_archive_companies"",""endpoint"":""/crm/objects/2026-09/companies/batch/archive"",""method"":""POST"",""outcome"":""Batch archive companies. Delete a batch of companies by ID. Deleted companies can be restored within 90 days of…"",""domain"":""companies"",""requiredParams"":[""inputs""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Represents a batch input payload containing a list of simple public object IDs."",""properties"":{""inputs"":{""type"":""array"",""description"":""An array of SimplePublicObjectId objects, each containing an ID of a CRM object."",""items"":{""type"":""object"",""description"":""Contains the Id of a Public Object"",""properties"":{""id"":{""type"":""string"",""description"":""The unique identifier for the object, represented as a string.""}},""required"":[""id""]}}},""required"":[""inputs""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_create_companies"",""endpoint"":""/crm/objects/2026-09/companies/batch/create"",""method"":""POST"",""outcome"":""Batch create companies. Create a batch of companies. The inputs array can contain a properties object to define…"",""domain"":""companies"",""requiredParams"":[""inputs""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Represents a batch input for creating multiple simple public objects in a single request."",""properties"":{""inputs"":{""type"":""array"",""description"":""An array of objects to be created, each defined by the SimplePublicObjectBatchInputForCreate schema."",""items"":{""type"":""object"",""description"":""An input object that contains a collection of objects to be created together in a batch."",""properties"":{""associations"":{""type"":""array"",""description"":""An array of associations for the CRM objects, where each association defines a relationship between…"",""items"":{""type"":""object"",""description"":""Represents the associations for a specific object in HubSpot, detailing the types of associations…""}},""objectWriteTraceId"":{""type"":""string"",""description"":""A string used to trace the write operation for the objects being created.""},""properties"":{""type"":""object"",""description"":""An object containing key-value pairs where keys are property names and values are the corresponding…""}},""required"":[""associations"",""properties""]}}},""required"":[""inputs""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_read_companies"",""endpoint"":""/crm/objects/2026-09/companies/batch/read"",""method"":""POST"",""outcome"":""Batch read companies. Retrieve a batch of companies by ID (companyId) or by a unique property (idProperty)."",""domain"":""companies"",""requiredParams"":[""inputs"",""properties"",""propertiesWithHistory""],""optionalParams"":[""archived"",""idProperty""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""archived"":{""type"":""boolean"",""description"":""Whether to return only results that have been archived.""}}},""body"":{""type"":""object"",""description"":""Specifies the input for reading a batch of CRM objects, including arrays of object IDs, requested…"",""properties"":{""idProperty"":{""type"":""string"",""description"":""When using a custom unique value property to retrieve records, the name of the property.""},""inputs"":{""type"":""array"",""description"":""An array of SimplePublicObjectId objects, each containing an ID that specifies which CRM objects to…"",""items"":{""type"":""object"",""description"":""Contains the Id of a Public Object"",""properties"":{""id"":{""type"":""string"",""description"":""The unique identifier for the object, represented as a string.""}},""required"":[""id""]}},""properties"":{""type"":""array"",""description"":""An array of strings representing the properties to be returned for each object in the batch read…"",""items"":{""type"":""string""}},""propertiesWithHistory"":{""type"":""array"",""description"":""An array of strings representing the properties to be returned along with their history of previous…"",""items"":{""type"":""string""}}},""required"":[""inputs"",""properties"",""propertiesWithHistory""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_update_companies"",""endpoint"":""/crm/objects/2026-09/companies/batch/update"",""method"":""POST"",""outcome"":""Batch update companies. Update a batch of companies by ID."",""domain"":""companies"",""requiredParams"":[""inputs""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Represents a batch input component used to handle multiple simple public objects in a single API…"",""properties"":{""inputs"":{""type"":""array"",""description"":""An array of SimplePublicObjectBatchInput objects, each representing a CRM object to be processed in…"",""items"":{""type"":""object"",""description"":""Contains an array of CRM object records to be processed in a batch operation, each defined by their…"",""properties"":{""id"":{""type"":""string"",""description"":""The ID to be updated. This can be the object ID, or the unique property value of the idProperty…""},""idProperty"":{""type"":""string"",""description"":""The name of a property whose values are unique for this object""},""objectWriteTraceId"":{""type"":""string"",""description"":""In each input object, set this field to a unique ID value to enable more granular debugging for…""},""properties"":{""type"":""object"",""description"":""The company property values to set.""}},""required"":[""id"",""properties""]}}},""required"":[""inputs""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_upsert_companies"",""endpoint"":""/crm/objects/2026-09/companies/batch/upsert"",""method"":""POST"",""outcome"":""Batch upsert companies. Create or update companies identified by a unique property value as specified by the…"",""domain"":""companies"",""requiredParams"":[""inputs""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Represents a batch input operation for upserting simple public objects in HubSpot."",""properties"":{""inputs"":{""type"":""array"",""description"":""An array of SimplePublicObjectBatchInputUpsert objects, each representing a CRM object to be…"",""items"":{""type"":""object"",""description"":""Represents an object used in batch upsert operations, containing an object’s unique identifier, its…"",""properties"":{""id"":{""type"":""string"",""description"":""The ID of the company to update.""},""idProperty"":{""type"":""string"",""description"":""The name of a property whose values are unique for this object""},""objectWriteTraceId"":{""type"":""string"",""description"":""In each input object, set this field to a unique ID value to enable more granular debugging for…""},""properties"":{""type"":""object"",""description"":""The company property values to set.""}},""required"":[""id"",""properties""]}}},""required"":[""inputs""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""merge_companies"",""endpoint"":""/crm/objects/2026-09/companies/merge"",""method"":""POST"",""outcome"":""Merge companies. Merge two company records. Learn more about merging records."",""domain"":""companies"",""requiredParams"":[""objectIdToMerge"",""primaryObjectId""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Input data for merging two records."",""properties"":{""objectIdToMerge"":{""type"":""string"",""description"":""The ID of the company to merge into the primary.""},""primaryObjectId"":{""type"":""string"",""description"":""The ID of the primary company, which the other will merge into.""}},""required"":[""objectIdToMerge"",""primaryObjectId""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""search_companies"",""endpoint"":""/crm/objects/2026-09/companies/search"",""method"":""POST"",""outcome"":""Search companies. Search for companies by filtering on properties, searching through associations, and…"",""domain"":""companies"",""requiredParams"":[""after"",""filterGroups"",""limit"",""properties"",""sorts""],""optionalParams"":[""query""],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Describes a search request"",""properties"":{""after"":{""type"":""string"",""description"":""A string representing the paging cursor token to retrieve the next set of results.""},""filterGroups"":{""type"":""array"",""description"":""An array of filter groups used to filter the search results."",""items"":{""type"":""object"",""description"":""Represents a group of filters used to query data within HubSpot."",""properties"":{""filters"":{""type"":""array"",""description"":""An array of filter objects, each specifying a condition for the search query."",""items"":{""type"":""object"",""description"":""Defines a single condition for searching CRM objects, specifying the property to filter on, the…""}}},""required"":[""filters""]}},""limit"":{""type"":""integer"",""format"":""int32"",""description"":""An integer specifying the maximum number of results to return.""},""properties"":{""type"":""array"",""description"":""An array of strings specifying the properties to be returned in the search results."",""items"":{""type"":""string""}},""query"":{""type"":""string"",""description"":""A string representing the search query to be applied.""},""sorts"":{""type"":""array"",""description"":""An array of strings specifying the sorting order of the search results."",""items"":{""type"":""string""}}},""required"":[""after"",""filterGroups"",""limit"",""properties"",""sorts""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""get_company"",""endpoint"":""/crm/objects/2026-09/companies/{companyId}"",""method"":""GET"",""outcome"":""Get company. Retrieve a company by its ID (companyId) or by a unique property (idProperty)."",""domain"":""companies"",""requiredParams"":[""companyId""],""optionalParams"":[""archived"",""associations"",""idProperty"",""properties"",""propertiesWithHistory""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""archived"":{""type"":""boolean"",""description"":""Whether to return only results that have been archived.""},""associations"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma separated list of object types to retrieve associated IDs for.""},""idProperty"":{""type"":""string"",""description"":""The name of a property whose values are unique for this object type""},""properties"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma separated list of the properties to be returned in the response.""},""propertiesWithHistory"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma separated list of the properties to be returned along with their history of previous values.""}}}},""description"":""Replace {companyId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""update_company"",""endpoint"":""/crm/objects/2026-09/companies/{companyId}"",""method"":""PATCH"",""outcome"":""Update company. Update a company by ID (companyId) or unique property value (idProperty)."",""domain"":""companies"",""requiredParams"":[""companyId"",""properties""],""optionalParams"":[""idProperty""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""idProperty"":{""type"":""string"",""description"":""The name of a property whose values are unique for this object type""}}},""body"":{""type"":""object"",""description"":""Represents the input required to update a CRM object, containing an object with property names and…"",""properties"":{""properties"":{""type"":""object"",""description"":""The company property values to set.""}},""required"":[""properties""]}},""description"":""Replace {companyId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""archive_company"",""endpoint"":""/crm/objects/2026-09/companies/{companyId}"",""method"":""DELETE"",""outcome"":""Archive company. Delete a company by ID. Deleted companies can be restored within 90 days of deletion."",""domain"":""companies"",""requiredParams"":[""companyId""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{},""description"":""Replace {companyId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""list_contacts"",""endpoint"":""/crm/objects/2026-09/contacts"",""method"":""GET"",""outcome"":""List contacts. Retrieve all contacts, using query parameters to specify the information that gets…"",""domain"":""contacts"",""requiredParams"":[],""optionalParams"":[""after"",""archived"",""associations"",""limit"",""properties"",""propertiesWithHistory""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""after"":{""type"":""string"",""description"":""The paging cursor token of the last successfully read resource will be returned as the…""},""archived"":{""type"":""boolean"",""description"":""Whether to return only results that have been archived.""},""associations"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma separated list of object types to retrieve associated IDs for.""},""limit"":{""type"":""integer"",""description"":""The maximum number of results to display per page.""},""properties"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma separated list of the properties to be returned in the response.""},""propertiesWithHistory"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma separated list of the properties to be returned along with their history of previous values.""}}}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""create_contact"",""endpoint"":""/crm/objects/2026-09/contacts"",""method"":""POST"",""outcome"":""Create contact. Create a single contact. Include a properties object to define property values for the…"",""domain"":""contacts"",""requiredParams"":[""associations"",""properties""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Is the input object used to create a new CRM object, containing the properties to be set and…"",""properties"":{""associations"":{""type"":""array"",""description"":""An array of associations that link this CRM object to other objects."",""items"":{""type"":""object"",""description"":""Represents the associations for a specific object in HubSpot, detailing the types of associations…"",""properties"":{""to"":{""type"":""object"",""description"":""Contains the Id of a Public Object""},""types"":{""type"":""array"",""description"":""An array of association specifications, each detailing the category and type of association between…"",""items"":{""type"":""object"",""description"":""Defines the type, direction, and details of the relationship between two CRM objects.""}}},""required"":[""to"",""types""]}},""properties"":{""type"":""object"",""description"":""An object containing key-value pairs representing the properties of the CRM object.""}},""required"":[""associations"",""properties""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_archive_contacts"",""endpoint"":""/crm/objects/2026-09/contacts/batch/archive"",""method"":""POST"",""outcome"":""Batch archive contacts. Archive a batch of contacts by ID. Archived contacts can be restored within 90 days of…"",""domain"":""contacts"",""requiredParams"":[""inputs""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Represents a batch input payload containing a list of simple public object IDs."",""properties"":{""inputs"":{""type"":""array"",""description"":""An array of SimplePublicObjectId objects, each representing a unique identifier for a CRM object."",""items"":{""type"":""object"",""description"":""Contains the Id of a Public Object"",""properties"":{""id"":{""type"":""string"",""description"":""The unique identifier for the object, represented as a string.""}},""required"":[""id""]}}},""required"":[""inputs""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_create_contacts"",""endpoint"":""/crm/objects/2026-09/contacts/batch/create"",""method"":""POST"",""outcome"":""Batch create contacts. Create a batch of contacts. The inputs array can contain a properties object to define…"",""domain"":""contacts"",""requiredParams"":[""inputs""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Represents a batch input for creating multiple simple public objects in a single request."",""properties"":{""inputs"":{""type"":""array"",""description"":""An array of objects, each representing a CRM object to be created."",""items"":{""type"":""object"",""description"":""An input object that contains a collection of objects to be created together in a batch."",""properties"":{""associations"":{""type"":""array"",""description"":""An array of associations for the CRM objects, where each association specifies the related object…"",""items"":{""type"":""object"",""description"":""Represents the associations for a specific object in HubSpot, detailing the types of associations…""}},""objectWriteTraceId"":{""type"":""string"",""description"":""A string used to trace the write operation for the objects being created.""},""properties"":{""type"":""object"",""description"":""An object containing key-value pairs representing the properties of the CRM objects to be created.""}},""required"":[""associations"",""properties""]}}},""required"":[""inputs""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_read_contacts"",""endpoint"":""/crm/objects/2026-09/contacts/batch/read"",""method"":""POST"",""outcome"":""Batch read contacts. Retrieve a batch of contacts by ID (contactId) or unique property value (idProperty)."",""domain"":""contacts"",""requiredParams"":[""inputs"",""properties"",""propertiesWithHistory""],""optionalParams"":[""archived"",""idProperty""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""archived"":{""type"":""boolean"",""description"":""Whether to return only results that have been archived.""}}},""body"":{""type"":""object"",""description"":""Specifies the input for reading a batch of CRM objects, including arrays of object IDs, requested…"",""properties"":{""idProperty"":{""type"":""string"",""description"":""When using a custom unique value property to retrieve records, the name of the property.""},""inputs"":{""type"":""array"",""description"":""An array of SimplePublicObjectId objects, each containing an ID of an object to be read."",""items"":{""type"":""object"",""description"":""Contains the Id of a Public Object"",""properties"":{""id"":{""type"":""string"",""description"":""The unique identifier for the object, represented as a string.""}},""required"":[""id""]}},""properties"":{""type"":""array"",""description"":""An array of strings representing the properties to be returned for each object."",""items"":{""type"":""string""}},""propertiesWithHistory"":{""type"":""array"",""description"":""An array of strings representing the properties to be returned along with their history of previous…"",""items"":{""type"":""string""}}},""required"":[""inputs"",""properties"",""propertiesWithHistory""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_update_contacts"",""endpoint"":""/crm/objects/2026-09/contacts/batch/update"",""method"":""POST"",""outcome"":""Batch update contacts. Update a batch of contacts by ID (contactId) or unique property value (idProperty)."",""domain"":""contacts"",""requiredParams"":[""inputs""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Represents a batch input component used to handle multiple simple public objects in a single API…"",""properties"":{""inputs"":{""type"":""array"",""description"":""An array of SimplePublicObjectBatchInput objects."",""items"":{""type"":""object"",""description"":""Contains an array of CRM object records to be processed in a batch operation, each defined by their…"",""properties"":{""id"":{""type"":""string"",""description"":""The ID of the contact to update. This can be the object ID, or the unique property value of the…""},""idProperty"":{""type"":""string"",""description"":""The name of a unique property, when identifying records by property.""},""objectWriteTraceId"":{""type"":""string"",""description"":""A string used to trace the write operation for debugging or tracking purposes.""},""properties"":{""type"":""object"",""description"":""An object containing key-value pairs representing the properties of the CRM object.""}},""required"":[""id"",""properties""]}}},""required"":[""inputs""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_upsert_contacts"",""endpoint"":""/crm/objects/2026-09/contacts/batch/upsert"",""method"":""POST"",""outcome"":""Batch upsert contacts. Upsert a batch of contacts. The inputs array can contain a properties object to define…"",""domain"":""contacts"",""requiredParams"":[""inputs""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Represents a batch input operation for upserting simple public objects in HubSpot."",""properties"":{""inputs"":{""type"":""array"",""description"":""An array of SimplePublicObjectBatchInputUpsert objects, each containing the properties and…"",""items"":{""type"":""object"",""description"":""Represents an object used in batch upsert operations, containing an object’s unique identifier, its…"",""properties"":{""id"":{""type"":""string"",""description"":""A string representing the unique identifier for the CRM object.""},""idProperty"":{""type"":""string"",""description"":""The name of a property whose values are unique for this object""},""objectWriteTraceId"":{""type"":""string"",""description"":""A string used to trace the write operation for debugging or logging purposes.""},""properties"":{""type"":""object"",""description"":""An object containing key-value pairs representing the properties of the CRM object.""}},""required"":[""id"",""properties""]}}},""required"":[""inputs""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""delete_contact_permanently_gdpr"",""endpoint"":""/crm/objects/2026-09/contacts/gdpr-delete"",""method"":""POST"",""outcome"":""Delete contact permanently (GDPR). Permanently delete a contact and all associated content to follow GDPR."",""domain"":""contacts"",""requiredParams"":[""objectId""],""optionalParams"":[""idProperty""],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""An input that contains the information required to process a public GDPR data deletion request."",""properties"":{""idProperty"":{""type"":""string"",""description"":""The name of a property whose values are unique for this object.""},""objectId"":{""type"":""string"",""description"":""The ID of the contact to permanently delete.""}},""required"":[""objectId""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""merge_contacts"",""endpoint"":""/crm/objects/2026-09/contacts/merge"",""method"":""POST"",""outcome"":""Merge contacts. Merge two contact records. Learn more about merging records."",""domain"":""contacts"",""requiredParams"":[""objectIdToMerge"",""primaryObjectId""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Input data for merging two records."",""properties"":{""objectIdToMerge"":{""type"":""string"",""description"":""The object ID of the record that the merge will not set as the current value after the merge.""},""primaryObjectId"":{""type"":""string"",""description"":""The object ID of the record that the merge will generally set as the current value after the merge.""}},""required"":[""objectIdToMerge"",""primaryObjectId""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""search_contacts"",""endpoint"":""/crm/objects/2026-09/contacts/search"",""method"":""POST"",""outcome"":""Search contacts. Search for contacts by filtering on properties, searching through associations, and…"",""domain"":""contacts"",""requiredParams"":[""after"",""filterGroups"",""limit"",""properties"",""sorts""],""optionalParams"":[""query""],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Describes a search request"",""properties"":{""after"":{""type"":""string"",""description"":""A string representing the paging cursor token to retrieve results after a specific point in the…""},""filterGroups"":{""type"":""array"",""description"":""An array of filter groups used to narrow down the search results."",""items"":{""type"":""object"",""description"":""Represents a group of filters used to query data within HubSpot."",""properties"":{""filters"":{""type"":""array"",""description"":""An array of filter objects that define the criteria for the search."",""items"":{""type"":""object"",""description"":""Defines a single condition for searching CRM objects, specifying the property to filter on, the…""}}},""required"":[""filters""]}},""limit"":{""type"":""integer"",""format"":""int32"",""description"":""An integer indicating the maximum number of results to return.""},""properties"":{""type"":""array"",""description"":""An array of strings specifying which properties of the objects should be included in the search…"",""items"":{""type"":""string""}},""query"":{""type"":""string"",""description"":""A string representing the search query to be applied to the objects.""},""sorts"":{""type"":""array"",""description"":""An array of strings specifying the sorting order of the search results."",""items"":{""type"":""string""}}},""required"":[""after"",""filterGroups"",""limit"",""properties"",""sorts""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""get_contact"",""endpoint"":""/crm/objects/2026-09/contacts/{contactId}"",""method"":""GET"",""outcome"":""Get contact. Retrieve a contact by its ID (contactId) or by a unique property (idProperty)."",""domain"":""contacts"",""requiredParams"":[""contactId""],""optionalParams"":[""archived"",""associations"",""idProperty"",""properties"",""propertiesWithHistory""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""archived"":{""type"":""boolean"",""description"":""Whether to return only results that have been archived.""},""associations"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma separated list of object types to retrieve associated IDs for.""},""idProperty"":{""type"":""string"",""description"":""The name of a property whose values are unique for this object type""},""properties"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma separated list of the properties to be returned in the response.""},""propertiesWithHistory"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma separated list of the properties to be returned along with their history of previous values.""}}}},""description"":""Replace {contactId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""update_contact"",""endpoint"":""/crm/objects/2026-09/contacts/{contactId}"",""method"":""PATCH"",""outcome"":""Update contact. Update an existing contact, identified by ID or email/unique property value."",""domain"":""contacts"",""requiredParams"":[""contactId"",""properties""],""optionalParams"":[""idProperty""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""idProperty"":{""type"":""string"",""description"":""The name of a property whose values are unique for this object type""}}},""body"":{""type"":""object"",""description"":""Represents the input required to update a CRM object, containing an object with property names and…"",""properties"":{""properties"":{""type"":""object"",""description"":""An object containing key-value pairs representing the properties of the CRM object to be updated.""}},""required"":[""properties""]}},""description"":""Replace {contactId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""archive_contact"",""endpoint"":""/crm/objects/2026-09/contacts/{contactId}"",""method"":""DELETE"",""outcome"":""Archive contact. Delete a contact by ID. Deleted contacts can be restored within 90 days of deletion."",""domain"":""contacts"",""requiredParams"":[""contactId""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{},""description"":""Replace {contactId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""list_deals"",""endpoint"":""/crm/objects/2026-09/0-3"",""method"":""GET"",""outcome"":""List deals. Read a page of deals. Control what is returned via the properties query param."",""domain"":""deals"",""requiredParams"":[],""optionalParams"":[""after"",""archived"",""associations"",""limit"",""properties"",""propertiesWithHistory""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""after"":{""type"":""string"",""description"":""The paging cursor token of the last successfully read resource will be returned as the…""},""archived"":{""type"":""boolean"",""description"":""Whether to return only results that have been archived.""},""associations"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma separated list of object types to retrieve associated IDs for.""},""limit"":{""type"":""integer"",""description"":""The maximum number of results to display per page.""},""properties"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma separated list of the properties to be returned in the response.""},""propertiesWithHistory"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma separated list of the properties to be returned along with their history of previous values.""}}}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""create_deal"",""endpoint"":""/crm/objects/2026-09/0-3"",""method"":""POST"",""outcome"":""Create deal. Create a deal with the given properties and return a copy of the object, including the ID."",""domain"":""deals"",""requiredParams"":[""associations"",""properties""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Is the input object used to create a new CRM object, containing the properties to be set and…"",""properties"":{""associations"":{""type"":""array"",""description"":""An array of associations that link this object to other objects."",""items"":{""type"":""object"",""description"":""Represents the associations for a specific object in HubSpot, detailing the types of associations…"",""properties"":{""to"":{""type"":""object"",""description"":""Contains the Id of a Public Object""},""types"":{""type"":""array"",""description"":""An array of association specifications, each detailing a specific type of association between the…"",""items"":{""type"":""object"",""description"":""Defines the type, direction, and details of the relationship between two CRM objects.""}}},""required"":[""to"",""types""]}},""properties"":{""type"":""object"",""description"":""Key-value pairs for setting properties for the new object.""}},""required"":[""associations"",""properties""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_archive_deals"",""endpoint"":""/crm/objects/2026-09/0-3/batch/archive"",""method"":""POST"",""outcome"":""Batch archive deals. Archive multiple deals using their IDs."",""domain"":""deals"",""requiredParams"":[""inputs""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Represents a batch input payload containing a list of simple public object IDs."",""properties"":{""inputs"":{""type"":""array"",""description"":""An array of SimplePublicObjectId objects, each representing a unique identifier for a CRM object."",""items"":{""type"":""object"",""description"":""Contains the Id of a Public Object"",""properties"":{""id"":{""type"":""string"",""description"":""The unique ID of the object.""}},""required"":[""id""]}}},""required"":[""inputs""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_create_deals"",""endpoint"":""/crm/objects/2026-09/0-3/batch/create"",""method"":""POST"",""outcome"":""Batch create deals. Create multiple deals in a single request."",""domain"":""deals"",""requiredParams"":[""inputs""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Represents a batch input for creating multiple simple public objects in a single request."",""properties"":{""inputs"":{""type"":""array"",""description"":""An array of SimplePublicObjectBatchInputForCreate objects, each containing the properties and…"",""items"":{""type"":""object"",""description"":""An input object that contains a collection of objects to be created together in a batch."",""properties"":{""associations"":{""type"":""array"",""description"":""An array of associations that define the relationships between the CRM objects being created and…"",""items"":{""type"":""object"",""description"":""Represents the associations for a specific object in HubSpot, detailing the types of associations…""}},""objectWriteTraceId"":{""type"":""string"",""description"":""An identifier used for tracing the creation or update request of the object.""},""properties"":{""type"":""object"",""description"":""Key value pairs representing the properties of the object.""}},""required"":[""associations"",""properties""]}}},""required"":[""inputs""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_read_deals"",""endpoint"":""/crm/objects/2026-09/0-3/batch/read"",""method"":""POST"",""outcome"":""Batch read deals. Retrieve records by record ID or include the idProperty parameter to retrieve records by…"",""domain"":""deals"",""requiredParams"":[""inputs"",""properties"",""propertiesWithHistory""],""optionalParams"":[""archived"",""idProperty""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""archived"":{""type"":""boolean"",""description"":""Whether to return only results that have been archived.""}}},""body"":{""type"":""object"",""description"":""Specifies the input for reading a batch of CRM objects, including arrays of object IDs, requested…"",""properties"":{""idProperty"":{""type"":""string"",""description"":""When using a custom unique value property to retrieve records, the name of the property.""},""inputs"":{""type"":""array"",""description"":""An array of SimplePublicObjectId objects, each representing an object to be read in the batch…"",""items"":{""type"":""object"",""description"":""Contains the Id of a Public Object"",""properties"":{""id"":{""type"":""string"",""description"":""The unique ID of the object.""}},""required"":[""id""]}},""properties"":{""type"":""array"",""description"":""Key-value pairs for setting properties for the new object."",""items"":{""type"":""string""}},""propertiesWithHistory"":{""type"":""array"",""description"":""Key-value pairs for setting properties for the new object and their histories."",""items"":{""type"":""string""}}},""required"":[""inputs"",""properties"",""propertiesWithHistory""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_update_deals"",""endpoint"":""/crm/objects/2026-09/0-3/batch/update"",""method"":""POST"",""outcome"":""Batch update deals. Update multiple deals using their internal IDs or unique property values."",""domain"":""deals"",""requiredParams"":[""inputs""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Represents a batch input component used to handle multiple simple public objects in a single API…"",""properties"":{""inputs"":{""type"":""array"",""description"":""An array of SimplePublicObjectBatchInput objects, each containing the properties and identifiers…"",""items"":{""type"":""object"",""description"":""Contains an array of CRM object records to be processed in a batch operation, each defined by their…"",""properties"":{""id"":{""type"":""string"",""description"":""The id to be updated. This can be the object id, or the unique property value of the idProperty…""},""idProperty"":{""type"":""string"",""description"":""The name of a property whose values are unique for this object""},""objectWriteTraceId"":{""type"":""string"",""description"":""A unique identifier for tracing the request.""},""properties"":{""type"":""object"",""description"":""Key-value pairs representing the properties of the object.""}},""required"":[""id"",""properties""]}}},""required"":[""inputs""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_upsert_deals"",""endpoint"":""/crm/objects/2026-09/0-3/batch/upsert"",""method"":""POST"",""outcome"":""Batch upsert deals. Create or update records identified by a unique property value as specified by the…"",""domain"":""deals"",""requiredParams"":[""inputs""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Represents a batch input operation for upserting simple public objects in HubSpot."",""properties"":{""inputs"":{""type"":""array"",""description"":""An array of SimplePublicObjectBatchInputUpsert objects, each containing the data for a single…"",""items"":{""type"":""object"",""description"":""Represents an object used in batch upsert operations, containing an object’s unique identifier, its…"",""properties"":{""id"":{""type"":""string"",""description"":""The unique ID of the object.""},""idProperty"":{""type"":""string"",""description"":""The name of a property whose values are unique for this object""},""objectWriteTraceId"":{""type"":""string"",""description"":""An identifier for tracing the creation request.""},""properties"":{""type"":""object"",""description"":""Key value pairs representing the properties of the object.""}},""required"":[""id"",""properties""]}}},""required"":[""inputs""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""merge_deals"",""endpoint"":""/crm/objects/2026-09/0-3/merge"",""method"":""POST"",""outcome"":""Merge deals. Combine two deals of the same type into a single deal."",""domain"":""deals"",""requiredParams"":[""objectIdToMerge"",""primaryObjectId""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Input data for merging two records."",""properties"":{""objectIdToMerge"":{""type"":""string"",""description"":""The ID of the object that will be merged into the primary object.""},""primaryObjectId"":{""type"":""string"",""description"":""The ID of the object that will remain after the merge.""}},""required"":[""objectIdToMerge"",""primaryObjectId""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""search_deals"",""endpoint"":""/crm/objects/2026-09/0-3/search"",""method"":""POST"",""outcome"":""Search deals. Search for deals using specified criteria and filters."",""domain"":""deals"",""requiredParams"":[""after"",""filterGroups"",""limit"",""properties"",""sorts""],""optionalParams"":[""query""],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Describes a search request"",""properties"":{""after"":{""type"":""string"",""description"":""A paging cursor token for retrieving subsequent pages.""},""filterGroups"":{""type"":""array"",""description"":""Up to 6 groups of filters defining additional query criteria."",""items"":{""type"":""object"",""description"":""Represents a group of filters used to query data within HubSpot."",""properties"":{""filters"":{""type"":""array"",""description"":""An array of filter objects that define the criteria for filtering."",""items"":{""type"":""object"",""description"":""Defines a single condition for searching CRM objects, specifying the property to filter on, the…""}}},""required"":[""filters""]}},""limit"":{""type"":""integer"",""format"":""int32"",""description"":""The maximum results to return, up to 200 objects.""},""properties"":{""type"":""array"",""description"":""A list of property names to include in the response."",""items"":{""type"":""string""}},""query"":{""type"":""string"",""description"":""The search query string, up to 3000 characters.""},""sorts"":{""type"":""array"",""description"":""Specifies sorting order based on object properties."",""items"":{""type"":""string""}}},""required"":[""after"",""filterGroups"",""limit"",""properties"",""sorts""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""get_deal"",""endpoint"":""/crm/objects/2026-09/0-3/{dealId}"",""method"":""GET"",""outcome"":""Get deal. Read an Object identified by {dealId}."",""domain"":""deals"",""requiredParams"":[""dealId""],""optionalParams"":[""archived"",""associations"",""idProperty"",""properties"",""propertiesWithHistory""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""archived"":{""type"":""boolean"",""description"":""Whether to return only results that have been archived.""},""associations"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma separated list of object types to retrieve associated IDs for.""},""idProperty"":{""type"":""string"",""description"":""The name of a property whose values are unique for this object type""},""properties"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma separated list of the properties to be returned in the response.""},""propertiesWithHistory"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma separated list of the properties to be returned along with their history of previous values.""}}}},""description"":""Replace {dealId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""update_deal"",""endpoint"":""/crm/objects/2026-09/0-3/{dealId}"",""method"":""PATCH"",""outcome"":""Update deal. Perform a partial update of an Object identified by {dealId}or optionally a unique…"",""domain"":""deals"",""requiredParams"":[""dealId"",""properties""],""optionalParams"":[""idProperty""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""idProperty"":{""type"":""string"",""description"":""The name of a property whose values are unique for this object type""}}},""body"":{""type"":""object"",""description"":""Represents the input required to update a CRM object, containing an object with property names and…"",""properties"":{""properties"":{""type"":""object"",""description"":""Key value pairs representing the properties of the object.""}},""required"":[""properties""]}},""description"":""Replace {dealId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""archive_deal"",""endpoint"":""/crm/objects/2026-09/0-3/{dealId}"",""method"":""DELETE"",""outcome"":""Archive deal. Move an Object identified by {dealId} to the recycling bin."",""domain"":""deals"",""requiredParams"":[""dealId""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{},""description"":""Replace {dealId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""list_discounts"",""endpoint"":""/crm/objects/2026-09/discounts"",""method"":""GET"",""outcome"":""List discounts. Read a page of objects of a specified type in your HubSpot account."",""domain"":""discounts"",""requiredParams"":[],""optionalParams"":[""after"",""archived"",""associations"",""limit"",""properties"",""propertiesWithHistory""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""after"":{""type"":""string"",""description"":""The paging cursor token of the last successfully read resource will be returned as the…""},""archived"":{""type"":""boolean"",""description"":""Whether to return only results that have been archived.""},""associations"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma separated list of object types to retrieve associated IDs for.""},""limit"":{""type"":""integer"",""description"":""The maximum number of results to display per page.""},""properties"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma separated list of the properties to be returned in the response.""},""propertiesWithHistory"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma separated list of the properties to be returned along with their history of previous values.""}}}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""create_discount"",""endpoint"":""/crm/objects/2026-09/discounts"",""method"":""POST"",""outcome"":""Create discount. Create a CRM object with the specified properties and receive a copy of the object…"",""domain"":""discounts"",""requiredParams"":[""associations"",""properties""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Is the input object used to create a new CRM object, containing the properties to be set and…"",""properties"":{""associations"":{""type"":""array"",""description"":""An array of associations that define relationships between this object and other objects."",""items"":{""type"":""object"",""description"":""Represents the associations for a specific object in HubSpot, detailing the types of associations…"",""properties"":{""to"":{""type"":""object"",""description"":""Contains the Id of a Public Object""},""types"":{""type"":""array"",""description"":""An array of association specifications, each detailing the type of association between the objects."",""items"":{""type"":""object"",""description"":""Defines the type, direction, and details of the relationship between two CRM objects.""}}},""required"":[""to"",""types""]}},""properties"":{""type"":""object"",""description"":""An object containing key-value pairs representing the properties of the CRM object to be created.""}},""required"":[""associations"",""properties""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_archive_discounts"",""endpoint"":""/crm/objects/2026-09/discounts/batch/archive"",""method"":""POST"",""outcome"":""Batch archive discounts. Archive a batch of CRM objects identified by their IDs."",""domain"":""discounts"",""requiredParams"":[""inputs""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Represents a batch input payload containing a list of simple public object IDs."",""properties"":{""inputs"":{""type"":""array"",""description"":""An array of SimplePublicObjectId objects, each containing a unique identifier for a CRM object."",""items"":{""type"":""object"",""description"":""Contains the Id of a Public Object"",""properties"":{""id"":{""type"":""string"",""description"":""The unique identifier for the CRM object.""}},""required"":[""id""]}}},""required"":[""inputs""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_create_discounts"",""endpoint"":""/crm/objects/2026-09/discounts/batch/create"",""method"":""POST"",""outcome"":""Batch create discounts. Create a batch of CRM objects with specified properties in your HubSpot account."",""domain"":""discounts"",""requiredParams"":[""inputs""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Represents a batch input for creating multiple simple public objects in a single request."",""properties"":{""inputs"":{""type"":""array"",""description"":""An array of SimplePublicObjectBatchInputForCreate objects, each containing the properties and…"",""items"":{""type"":""object"",""description"":""An input object that contains a collection of objects to be created together in a batch."",""properties"":{""associations"":{""type"":""array"",""description"":""An array of associations for the CRM objects, where each association specifies the related object…"",""items"":{""type"":""object"",""description"":""Represents the associations for a specific object in HubSpot, detailing the types of associations…""}},""objectWriteTraceId"":{""type"":""string"",""description"":""A string used to trace the write operation for debugging or tracking purposes.""},""properties"":{""type"":""object"",""description"":""An object containing key-value pairs representing the properties of the CRM objects to be created.""}},""required"":[""associations"",""properties""]}}},""required"":[""inputs""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_read_discounts"",""endpoint"":""/crm/objects/2026-09/discounts/batch/read"",""method"":""POST"",""outcome"":""Batch read discounts. Retrieve a batch of CRM objects by their internal IDs or unique property values."",""domain"":""discounts"",""requiredParams"":[""inputs"",""properties"",""propertiesWithHistory""],""optionalParams"":[""archived"",""idProperty""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""archived"":{""type"":""boolean"",""description"":""Whether to return only results that have been archived.""}}},""body"":{""type"":""object"",""description"":""Specifies the input for reading a batch of CRM objects, including arrays of object IDs, requested…"",""properties"":{""idProperty"":{""type"":""string"",""description"":""When using a custom unique value property to retrieve records, the name of the property.""},""inputs"":{""type"":""array"",""description"":""An array of SimplePublicObjectId objects, each containing an ID of the object to be read."",""items"":{""type"":""object"",""description"":""Contains the Id of a Public Object"",""properties"":{""id"":{""type"":""string"",""description"":""The unique identifier for the CRM object.""}},""required"":[""id""]}},""properties"":{""type"":""array"",""description"":""An array of strings representing the properties to be returned in the response for each object."",""items"":{""type"":""string""}},""propertiesWithHistory"":{""type"":""array"",""description"":""An array of strings specifying the properties to be returned along with their history of previous…"",""items"":{""type"":""string""}}},""required"":[""inputs"",""properties"",""propertiesWithHistory""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_update_discounts"",""endpoint"":""/crm/objects/2026-09/discounts/batch/update"",""method"":""POST"",""outcome"":""Batch update discounts. Update a batch of CRM objects by specifying their properties."",""domain"":""discounts"",""requiredParams"":[""inputs""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Represents a batch input component used to handle multiple simple public objects in a single API…"",""properties"":{""inputs"":{""type"":""array"",""description"":""An array of SimplePublicObjectBatchInput objects, each containing the properties and identifiers…"",""items"":{""type"":""object"",""description"":""Contains an array of CRM object records to be processed in a batch operation, each defined by their…"",""properties"":{""id"":{""type"":""string"",""description"":""The id to be updated. This can be the object id, or the unique property value of the idProperty…""},""idProperty"":{""type"":""string"",""description"":""The name of a property whose values are unique for this object""},""objectWriteTraceId"":{""type"":""string"",""description"":""An optional string used to trace the write operations on the objects.""},""properties"":{""type"":""object"",""description"":""A map of property names to their values for the objects being processed.""}},""required"":[""id"",""properties""]}}},""required"":[""inputs""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_upsert_discounts"",""endpoint"":""/crm/objects/2026-09/discounts/batch/upsert"",""method"":""POST"",""outcome"":""Batch upsert discounts. Create or update a batch of CRM objects by their unique property values."",""domain"":""discounts"",""requiredParams"":[""inputs""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Represents a batch input operation for upserting simple public objects in HubSpot."",""properties"":{""inputs"":{""type"":""array"",""description"":""An array of SimplePublicObjectBatchInputUpsert items, each representing an object to be upserted."",""items"":{""type"":""object"",""description"":""Represents an object used in batch upsert operations, containing an object’s unique identifier, its…"",""properties"":{""id"":{""type"":""string"",""description"":""A string representing the unique identifier of the CRM object.""},""idProperty"":{""type"":""string"",""description"":""The name of a property whose values are unique for this object""},""objectWriteTraceId"":{""type"":""string"",""description"":""A string used to trace the write operation for debugging or tracking purposes.""},""properties"":{""type"":""object"",""description"":""An object containing key-value pairs representing the properties of the CRM object.""}},""required"":[""id"",""properties""]}}},""required"":[""inputs""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""search_discounts"",""endpoint"":""/crm/objects/2026-09/discounts/search"",""method"":""POST"",""outcome"":""Search discounts. Search for CRM objects of a specified type using various filters and criteria."",""domain"":""discounts"",""requiredParams"":[""after"",""filterGroups"",""limit"",""properties"",""sorts""],""optionalParams"":[""query""],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Describes a search request"",""properties"":{""after"":{""type"":""string"",""description"":""A string used as a paging cursor token. It represents the last successfully read resource and is…""},""filterGroups"":{""type"":""array"",""description"":""An array of filter groups used to narrow down the search results."",""items"":{""type"":""object"",""description"":""Represents a group of filters used to query data within HubSpot."",""properties"":{""filters"":{""type"":""array"",""description"":""An array of Filter objects that define the criteria for the search."",""items"":{""type"":""object"",""description"":""Defines a single condition for searching CRM objects, specifying the property to filter on, the…""}}},""required"":[""filters""]}},""limit"":{""type"":""integer"",""format"":""int32"",""description"":""An integer indicating the maximum number of results to return.""},""properties"":{""type"":""array"",""description"":""An array of strings specifying the properties to be returned in the search results."",""items"":{""type"":""string""}},""query"":{""type"":""string"",""description"":""A string representing a search query to match against the objects' properties.""},""sorts"":{""type"":""array"",""description"":""An array of strings specifying the sort order of the search results."",""items"":{""type"":""string""}}},""required"":[""after"",""filterGroups"",""limit"",""properties"",""sorts""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""get_discount"",""endpoint"":""/crm/objects/2026-09/discounts/{discountId}"",""method"":""GET"",""outcome"":""Get discount. Read an Object identified by {objectId}."",""domain"":""discounts"",""requiredParams"":[""discountId""],""optionalParams"":[""archived"",""associations"",""idProperty"",""properties"",""propertiesWithHistory""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""archived"":{""type"":""boolean"",""description"":""Whether to return only results that have been archived.""},""associations"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma separated list of object types to retrieve associated IDs for.""},""idProperty"":{""type"":""string"",""description"":""The name of a property whose values are unique for this object type""},""properties"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma separated list of the properties to be returned in the response.""},""propertiesWithHistory"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma separated list of the properties to be returned along with their history of previous values.""}}}},""description"":""Replace {discountId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""update_discount"",""endpoint"":""/crm/objects/2026-09/discounts/{discountId}"",""method"":""PATCH"",""outcome"":""Update discount. Perform a partial update of an Object identified by {objectId}."",""domain"":""discounts"",""requiredParams"":[""discountId"",""properties""],""optionalParams"":[""idProperty""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""idProperty"":{""type"":""string"",""description"":""The name of a property whose values are unique for this object type""}}},""body"":{""type"":""object"",""description"":""Represents the input required to update a CRM object, containing an object with property names and…"",""properties"":{""properties"":{""type"":""object"",""description"":""A map of property names to their values, where each property is represented as a string.""}},""required"":[""properties""]}},""description"":""Replace {discountId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""archive_discount"",""endpoint"":""/crm/objects/2026-09/discounts/{discountId}"",""method"":""DELETE"",""outcome"":""Archive discount. Move an object identified by {objectId} to the recycling bin."",""domain"":""discounts"",""requiredParams"":[""discountId""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{},""description"":""Replace {discountId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""list_feedback_submissions"",""endpoint"":""/crm/objects/2026-09/feedback_submissions"",""method"":""GET"",""outcome"":""List feedback submissions. Read a page of CRM objects of a specified type."",""domain"":""feedback_submissions"",""requiredParams"":[],""optionalParams"":[""after"",""archived"",""associations"",""limit"",""properties"",""propertiesWithHistory""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""after"":{""type"":""string"",""description"":""The paging cursor token of the last successfully read resource will be returned as the…""},""archived"":{""type"":""boolean"",""description"":""Whether to return only results that have been archived.""},""associations"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma separated list of object types to retrieve associated IDs for.""},""limit"":{""type"":""integer"",""description"":""The maximum number of results to display per page.""},""properties"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma separated list of the properties to be returned in the response.""},""propertiesWithHistory"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma separated list of the properties to be returned along with their history of previous values.""}}}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_read_feedback_submissions"",""endpoint"":""/crm/objects/2026-09/feedback_submissions/batch/read"",""method"":""POST"",""outcome"":""Batch read feedback submissions. Retrieve a batch of CRM objects by their internal IDs or unique property values."",""domain"":""feedback_submissions"",""requiredParams"":[""inputs"",""properties"",""propertiesWithHistory""],""optionalParams"":[""archived"",""idProperty""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""archived"":{""type"":""boolean"",""description"":""Whether to return only results that have been archived.""}}},""body"":{""type"":""object"",""description"":""Specifies the input for reading a batch of CRM objects, including arrays of object IDs, requested…"",""properties"":{""idProperty"":{""type"":""string"",""description"":""When using a custom unique value property to retrieve records, the name of the property.""},""inputs"":{""type"":""array"",""description"":""An array of SimplePublicObjectId objects, each representing an object to be read by its ID."",""items"":{""type"":""object"",""description"":""Contains the Id of a Public Object"",""properties"":{""id"":{""type"":""string"",""description"":""The unique identifier for the object, represented as a string.""}},""required"":[""id""]}},""properties"":{""type"":""array"",""description"":""An array of strings specifying the properties to be returned in the response."",""items"":{""type"":""string""}},""propertiesWithHistory"":{""type"":""array"",""description"":""An array of strings specifying the properties to be returned along with their history of previous…"",""items"":{""type"":""string""}}},""required"":[""inputs"",""properties"",""propertiesWithHistory""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""search_feedback_submissions"",""endpoint"":""/crm/objects/2026-09/feedback_submissions/search"",""method"":""POST"",""outcome"":""Search feedback submissions. Search for CRM objects of a specified type using various filters and criteria."",""domain"":""feedback_submissions"",""requiredParams"":[""after"",""filterGroups"",""limit"",""properties"",""sorts""],""optionalParams"":[""query""],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Describes a search request"",""properties"":{""after"":{""type"":""string"",""description"":""A string representing the paging cursor token to retrieve the next set of results in a paginated…""},""filterGroups"":{""type"":""array"",""description"":""An array of FilterGroup objects that define the filtering criteria for the search."",""items"":{""type"":""object"",""description"":""Represents a group of filters used to query data within HubSpot."",""properties"":{""filters"":{""type"":""array"",""description"":""An array of filter objects that define the criteria for the search."",""items"":{""type"":""object"",""description"":""Defines a single condition for searching CRM objects, specifying the property to filter on, the…""}}},""required"":[""filters""]}},""limit"":{""type"":""integer"",""format"":""int32"",""description"":""An integer specifying the maximum number of results to return in the search response.""},""properties"":{""type"":""array"",""description"":""An array of strings specifying the properties to be included in the search results."",""items"":{""type"":""string""}},""query"":{""type"":""string"",""description"":""A string representing a search query to match against the CRM objects.""},""sorts"":{""type"":""array"",""description"":""An array of strings specifying the properties by which the search results should be sorted."",""items"":{""type"":""string""}}},""required"":[""after"",""filterGroups"",""limit"",""properties"",""sorts""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""get_feedback_submission"",""endpoint"":""/crm/objects/2026-09/feedback_submissions/{feedbackSubmissionId}"",""method"":""GET"",""outcome"":""Get feedback submission. Read an object identified by {objectId} in the HubSpot CRM."",""domain"":""feedback_submissions"",""requiredParams"":[""feedbackSubmissionId""],""optionalParams"":[""archived"",""associations"",""idProperty"",""properties"",""propertiesWithHistory""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""archived"":{""type"":""boolean"",""description"":""Whether to return only results that have been archived.""},""associations"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma separated list of object types to retrieve associated IDs for.""},""idProperty"":{""type"":""string"",""description"":""The name of a property whose values are unique for this object type""},""properties"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma separated list of the properties to be returned in the response.""},""propertiesWithHistory"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma separated list of the properties to be returned along with their history of previous values.""}}}},""description"":""Replace {feedbackSubmissionId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""list_fees"",""endpoint"":""/crm/objects/2026-09/fees"",""method"":""GET"",""outcome"":""List fees. Retrieve a page of CRM objects of a specified type."",""domain"":""fees"",""requiredParams"":[],""optionalParams"":[""after"",""archived"",""associations"",""limit"",""properties"",""propertiesWithHistory""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""after"":{""type"":""string"",""description"":""The paging cursor token of the last successfully read resource will be returned as the…""},""archived"":{""type"":""boolean"",""description"":""Whether to return only results that have been archived.""},""associations"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma separated list of object types to retrieve associated IDs for.""},""limit"":{""type"":""integer"",""description"":""The maximum number of results to display per page.""},""properties"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma separated list of the properties to be returned in the response.""},""propertiesWithHistory"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma separated list of the properties to be returned along with their history of previous values.""}}}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""create_fee"",""endpoint"":""/crm/objects/2026-09/fees"",""method"":""POST"",""outcome"":""Create fee. Create a CRM object with the specified properties and receive a copy of the object…"",""domain"":""fees"",""requiredParams"":[""associations"",""properties""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Is the input object used to create a new CRM object, containing the properties to be set and…"",""properties"":{""associations"":{""type"":""array"",""description"":""An array of objects that define the associations between the new CRM object and other existing…"",""items"":{""type"":""object"",""description"":""Represents the associations for a specific object in HubSpot, detailing the types of associations…"",""properties"":{""to"":{""type"":""object"",""description"":""Contains the Id of a Public Object""},""types"":{""type"":""array"",""description"":""An array of association specifications, each detailing the type of association between the objects."",""items"":{""type"":""object"",""description"":""Defines the type, direction, and details of the relationship between two CRM objects.""}}},""required"":[""to"",""types""]}},""properties"":{""type"":""object"",""description"":""An object containing key-value pairs representing the properties of the CRM object to be created.""}},""required"":[""associations"",""properties""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_archive_fees"",""endpoint"":""/crm/objects/2026-09/fees/batch/archive"",""method"":""POST"",""outcome"":""Batch archive fees. Archive a batch of CRM objects by their IDs."",""domain"":""fees"",""requiredParams"":[""inputs""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Represents a batch input payload containing a list of simple public object IDs."",""properties"":{""inputs"":{""type"":""array"",""description"":""An array of SimplePublicObjectId objects, each containing an ID of a simple public object to be…"",""items"":{""type"":""object"",""description"":""Contains the Id of a Public Object"",""properties"":{""id"":{""type"":""string"",""description"":""The unique identifier for the object, represented as a string.""}},""required"":[""id""]}}},""required"":[""inputs""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_create_fees"",""endpoint"":""/crm/objects/2026-09/fees/batch/create"",""method"":""POST"",""outcome"":""Batch create fees. Create a batch of CRM objects of a specified type in HubSpot."",""domain"":""fees"",""requiredParams"":[""inputs""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Represents a batch input for creating multiple simple public objects in a single request."",""properties"":{""inputs"":{""type"":""array"",""description"":""An array of objects to be created, each represented by a SimplePublicObjectBatchInputForCreate."",""items"":{""type"":""object"",""description"":""An input object that contains a collection of objects to be created together in a batch."",""properties"":{""associations"":{""type"":""array"",""description"":""An array of objects representing associations between the CRM object being created and other…"",""items"":{""type"":""object"",""description"":""Represents the associations for a specific object in HubSpot, detailing the types of associations…""}},""objectWriteTraceId"":{""type"":""string"",""description"":""A string used to trace the write operation for debugging or logging purposes.""},""properties"":{""type"":""object"",""description"":""An object containing key-value pairs where keys are property names and values are the corresponding…""}},""required"":[""associations"",""properties""]}}},""required"":[""inputs""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_read_fees"",""endpoint"":""/crm/objects/2026-09/fees/batch/read"",""method"":""POST"",""outcome"":""Batch read fees. Retrieve a batch of CRM objects by their internal IDs or unique property values."",""domain"":""fees"",""requiredParams"":[""inputs"",""properties"",""propertiesWithHistory""],""optionalParams"":[""archived"",""idProperty""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""archived"":{""type"":""boolean"",""description"":""Whether to return only results that have been archived.""}}},""body"":{""type"":""object"",""description"":""Specifies the input for reading a batch of CRM objects, including arrays of object IDs, requested…"",""properties"":{""idProperty"":{""type"":""string"",""description"":""When using a custom unique value property to retrieve records, the name of the property.""},""inputs"":{""type"":""array"",""description"":""An array of SimplePublicObjectId objects, each containing an ID that identifies the CRM objects to…"",""items"":{""type"":""object"",""description"":""Contains the Id of a Public Object"",""properties"":{""id"":{""type"":""string"",""description"":""The unique identifier for the object, represented as a string.""}},""required"":[""id""]}},""properties"":{""type"":""array"",""description"":""An array of strings representing the properties to be returned in the response."",""items"":{""type"":""string""}},""propertiesWithHistory"":{""type"":""array"",""description"":""An array of strings representing the properties to be returned along with their history of previous…"",""items"":{""type"":""string""}}},""required"":[""inputs"",""properties"",""propertiesWithHistory""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_update_fees"",""endpoint"":""/crm/objects/2026-09/fees/batch/update"",""method"":""POST"",""outcome"":""Batch update fees. Update a batch of CRM objects in your HubSpot account."",""domain"":""fees"",""requiredParams"":[""inputs""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Represents a batch input component used to handle multiple simple public objects in a single API…"",""properties"":{""inputs"":{""type"":""array"",""description"":""An array of SimplePublicObjectBatchInput objects, each containing the properties and identifiers…"",""items"":{""type"":""object"",""description"":""Contains an array of CRM object records to be processed in a batch operation, each defined by their…"",""properties"":{""id"":{""type"":""string"",""description"":""The id to be updated. This can be the object id, or the unique property value of the idProperty…""},""idProperty"":{""type"":""string"",""description"":""The name of a property whose values are unique for this object""},""objectWriteTraceId"":{""type"":""string"",""description"":""A string used to trace the write operation for debugging or logging purposes.""},""properties"":{""type"":""object"",""description"":""A map of property names to their values, representing the data of the CRM object.""}},""required"":[""id"",""properties""]}}},""required"":[""inputs""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_upsert_fees"",""endpoint"":""/crm/objects/2026-09/fees/batch/upsert"",""method"":""POST"",""outcome"":""Batch upsert fees. Create or update a batch of CRM objects by unique property values."",""domain"":""fees"",""requiredParams"":[""inputs""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Represents a batch input operation for upserting simple public objects in HubSpot."",""properties"":{""inputs"":{""type"":""array"",""description"":""An array of SimplePublicObjectBatchInputUpsert objects, each representing a CRM object to be…"",""items"":{""type"":""object"",""description"":""Represents an object used in batch upsert operations, containing an object’s unique identifier, its…"",""properties"":{""id"":{""type"":""string"",""description"":""A string representing the unique identifier for the object.""},""idProperty"":{""type"":""string"",""description"":""The name of a property whose values are unique for this object""},""objectWriteTraceId"":{""type"":""string"",""description"":""An optional string identifier used to trace the write operation for debugging or logging purposes.""},""properties"":{""type"":""object"",""description"":""A map of property names to their values for the object. Each property is a string.""}},""required"":[""id"",""properties""]}}},""required"":[""inputs""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""search_fees"",""endpoint"":""/crm/objects/2026-09/fees/search"",""method"":""POST"",""outcome"":""Search fees. Perform a search for CRM objects of a specified type using various filters and criteria."",""domain"":""fees"",""requiredParams"":[""after"",""filterGroups"",""limit"",""properties"",""sorts""],""optionalParams"":[""query""],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Describes a search request"",""properties"":{""after"":{""type"":""string"",""description"":""A string representing the paging cursor token, used to retrieve the next set of results in a…""},""filterGroups"":{""type"":""array"",""description"":""An array of filter groups used to narrow down the search results."",""items"":{""type"":""object"",""description"":""Represents a group of filters used to query data within HubSpot."",""properties"":{""filters"":{""type"":""array"",""description"":""An array of filter objects that specify the conditions to apply in the search."",""items"":{""type"":""object"",""description"":""Defines a single condition for searching CRM objects, specifying the property to filter on, the…""}}},""required"":[""filters""]}},""limit"":{""type"":""integer"",""format"":""int32"",""description"":""An integer specifying the maximum number of results to return.""},""properties"":{""type"":""array"",""description"":""An array of strings indicating which properties of the objects should be included in the search…"",""items"":{""type"":""string""}},""query"":{""type"":""string"",""description"":""A string used to perform a full-text search across the specified properties.""},""sorts"":{""type"":""array"",""description"":""An array of strings specifying the sorting order of the search results."",""items"":{""type"":""string""}}},""required"":[""after"",""filterGroups"",""limit"",""properties"",""sorts""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""get_fee"",""endpoint"":""/crm/objects/2026-09/fees/{feeId}"",""method"":""GET"",""outcome"":""Get fee. Read an object identified by objectId."",""domain"":""fees"",""requiredParams"":[""feeId""],""optionalParams"":[""archived"",""associations"",""idProperty"",""properties"",""propertiesWithHistory""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""archived"":{""type"":""boolean"",""description"":""Whether to return only results that have been archived.""},""associations"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma separated list of object types to retrieve associated IDs for.""},""idProperty"":{""type"":""string"",""description"":""The name of a property whose values are unique for this object type""},""properties"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma separated list of the properties to be returned in the response.""},""propertiesWithHistory"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma separated list of the properties to be returned along with their history of previous values.""}}}},""description"":""Replace {feeId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""update_fee"",""endpoint"":""/crm/objects/2026-09/fees/{feeId}"",""method"":""PATCH"",""outcome"":""Update fee. Perform a partial update of an Object identified by {objectId}."",""domain"":""fees"",""requiredParams"":[""feeId"",""properties""],""optionalParams"":[""idProperty""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""idProperty"":{""type"":""string"",""description"":""The name of a property whose values are unique for this object type""}}},""body"":{""type"":""object"",""description"":""Represents the input required to update a CRM object, containing an object with property names and…"",""properties"":{""properties"":{""type"":""object"",""description"":""An object containing key-value pairs where each key is a property name and the value is the…""}},""required"":[""properties""]}},""description"":""Replace {feeId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""archive_fee"",""endpoint"":""/crm/objects/2026-09/fees/{feeId}"",""method"":""DELETE"",""outcome"":""Archive fee. Move an Object identified by {objectId} to the recycling bin."",""domain"":""fees"",""requiredParams"":[""feeId""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{},""description"":""Replace {feeId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""list_goal_targets"",""endpoint"":""/crm/objects/2026-09/goal_targets"",""method"":""GET"",""outcome"":""List goal targets. Read a page of goal targets. Control what is returned via the properties query param."",""domain"":""goal_targets"",""requiredParams"":[],""optionalParams"":[""after"",""archived"",""associations"",""limit"",""properties"",""propertiesWithHistory""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""after"":{""type"":""string"",""description"":""The paging cursor token of the last successfully read resource will be returned as the…""},""archived"":{""type"":""boolean"",""description"":""Whether to return only results that have been archived.""},""associations"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma separated list of object types to retrieve associated IDs for.""},""limit"":{""type"":""integer"",""description"":""The maximum number of results to display per page.""},""properties"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma separated list of the properties to be returned in the response.""},""propertiesWithHistory"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma separated list of the properties to be returned along with their history of previous values.""}}}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""create_goal_target"",""endpoint"":""/crm/objects/2026-09/goal_targets"",""method"":""POST"",""outcome"":""Create goal target. Create a goal target with the given properties and return a copy of the object, including…"",""domain"":""goal_targets"",""requiredParams"":[""associations"",""properties""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Is the input object used to create a new CRM object, containing the properties to be set and…"",""properties"":{""associations"":{""type"":""array"",""description"":""An array of associations that define relationships between the new CRM object and other existing…"",""items"":{""type"":""object"",""description"":""Represents the associations for a specific object in HubSpot, detailing the types of associations…"",""properties"":{""to"":{""type"":""object"",""description"":""Contains the Id of a Public Object""},""types"":{""type"":""array"",""description"":""An array of association specifications, each defining a type of relationship between the objects."",""items"":{""type"":""object"",""description"":""Defines the type, direction, and details of the relationship between two CRM objects.""}}},""required"":[""to"",""types""]}},""properties"":{""type"":""object"",""description"":""An object containing key-value pairs where keys are property names and values are the corresponding…""}},""required"":[""associations"",""properties""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_archive_goal_targets"",""endpoint"":""/crm/objects/2026-09/goal_targets/batch/archive"",""method"":""POST"",""outcome"":""Batch archive goal targets. Archive multiple goal targets in a single batch operation using their IDs."",""domain"":""goal_targets"",""requiredParams"":[""inputs""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Represents a batch input payload containing a list of simple public object IDs."",""properties"":{""inputs"":{""type"":""array"",""description"":""An array of SimplePublicObjectId objects, each representing the ID of a CRM object to be included…"",""items"":{""type"":""object"",""description"":""Contains the Id of a Public Object"",""properties"":{""id"":{""type"":""string"",""description"":""The unique identifier for the object, represented as a string.""}},""required"":[""id""]}}},""required"":[""inputs""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_create_goal_targets"",""endpoint"":""/crm/objects/2026-09/goal_targets/batch/create"",""method"":""POST"",""outcome"":""Batch create goal targets. Create multiple goal targets in a single batch operation."",""domain"":""goal_targets"",""requiredParams"":[""inputs""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Represents a batch input for creating multiple simple public objects in a single request."",""properties"":{""inputs"":{""type"":""array"",""description"":""An array of objects, each representing a CRM object to be created."",""items"":{""type"":""object"",""description"":""An input object that contains a collection of objects to be created together in a batch."",""properties"":{""associations"":{""type"":""array"",""description"":""An array of associations to be established for each object being created."",""items"":{""type"":""object"",""description"":""Represents the associations for a specific object in HubSpot, detailing the types of associations…""}},""objectWriteTraceId"":{""type"":""string"",""description"":""A string used to trace the write operation for the object creation.""},""properties"":{""type"":""object"",""description"":""An object containing key-value pairs representing the properties of the CRM objects to be created.""}},""required"":[""associations"",""properties""]}}},""required"":[""inputs""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_read_goal_targets"",""endpoint"":""/crm/objects/2026-09/goal_targets/batch/read"",""method"":""POST"",""outcome"":""Batch read goal targets. Retrieve records by record ID or include the idProperty parameter to retrieve records by…"",""domain"":""goal_targets"",""requiredParams"":[""inputs"",""properties"",""propertiesWithHistory""],""optionalParams"":[""archived"",""idProperty""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""archived"":{""type"":""boolean"",""description"":""Whether to return only results that have been archived.""}}},""body"":{""type"":""object"",""description"":""Specifies the input for reading a batch of CRM objects, including arrays of object IDs, requested…"",""properties"":{""idProperty"":{""type"":""string"",""description"":""When using a custom unique value property to retrieve records, the name of the property.""},""inputs"":{""type"":""array"",""description"":""An array of SimplePublicObjectId objects, each representing an object to be read by its ID."",""items"":{""type"":""object"",""description"":""Contains the Id of a Public Object"",""properties"":{""id"":{""type"":""string"",""description"":""The unique identifier for the object, represented as a string.""}},""required"":[""id""]}},""properties"":{""type"":""array"",""description"":""An array of strings representing the properties to be returned in the response."",""items"":{""type"":""string""}},""propertiesWithHistory"":{""type"":""array"",""description"":""An array of strings representing the properties to be returned along with their history of previous…"",""items"":{""type"":""string""}}},""required"":[""inputs"",""properties"",""propertiesWithHistory""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_update_goal_targets"",""endpoint"":""/crm/objects/2026-09/goal_targets/batch/update"",""method"":""POST"",""outcome"":""Batch update goal targets. Update multiple goal targets in a single batch operation using their internal IDs or…"",""domain"":""goal_targets"",""requiredParams"":[""inputs""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Represents a batch input component used to handle multiple simple public objects in a single API…"",""properties"":{""inputs"":{""type"":""array"",""description"":""An array of SimplePublicObjectBatchInput objects, each containing the properties and optional…"",""items"":{""type"":""object"",""description"":""Contains an array of CRM object records to be processed in a batch operation, each defined by their…"",""properties"":{""id"":{""type"":""string"",""description"":""The id to be updated. This can be the object id, or the unique property value of the idProperty…""},""idProperty"":{""type"":""string"",""description"":""The name of a property whose values are unique for this object""},""objectWriteTraceId"":{""type"":""string"",""description"":""A string used to trace the write operation for debugging or logging purposes.""},""properties"":{""type"":""object"",""description"":""An object containing key-value pairs where keys are property names and values are the corresponding…""}},""required"":[""id"",""properties""]}}},""required"":[""inputs""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_upsert_goal_targets"",""endpoint"":""/crm/objects/2026-09/goal_targets/batch/upsert"",""method"":""POST"",""outcome"":""Batch upsert goal targets. Create or update records identified by a unique property value as specified by the…"",""domain"":""goal_targets"",""requiredParams"":[""inputs""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Represents a batch input operation for upserting simple public objects in HubSpot."",""properties"":{""inputs"":{""type"":""array"",""description"":""An array of SimplePublicObjectBatchInputUpsert objects, each representing a CRM object to be…"",""items"":{""type"":""object"",""description"":""Represents an object used in batch upsert operations, containing an object’s unique identifier, its…"",""properties"":{""id"":{""type"":""string"",""description"":""A string representing the unique identifier of the object.""},""idProperty"":{""type"":""string"",""description"":""The name of a property whose values are unique for this object""},""objectWriteTraceId"":{""type"":""string"",""description"":""A string used to trace the write operations for the object.""},""properties"":{""type"":""object"",""description"":""An object containing key-value pairs representing the properties of the CRM object.""}},""required"":[""id"",""properties""]}}},""required"":[""inputs""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""search_goal_targets"",""endpoint"":""/crm/objects/2026-09/goal_targets/search"",""method"":""POST"",""outcome"":""Search goal targets. Search for goal targets using specified criteria."",""domain"":""goal_targets"",""requiredParams"":[""after"",""filterGroups"",""limit"",""properties"",""sorts""],""optionalParams"":[""query""],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Describes a search request"",""properties"":{""after"":{""type"":""string"",""description"":""A string representing the paging cursor token to retrieve results after a specific point in the…""},""filterGroups"":{""type"":""array"",""description"":""An array of filter groups that define the conditions objects must meet to be included in the search…"",""items"":{""type"":""object"",""description"":""Represents a group of filters used to query data within HubSpot."",""properties"":{""filters"":{""type"":""array"",""description"":""An array of filter objects that define the criteria for filtering CRM objects."",""items"":{""type"":""object"",""description"":""Defines a single condition for searching CRM objects, specifying the property to filter on, the…""}}},""required"":[""filters""]}},""limit"":{""type"":""integer"",""format"":""int32"",""description"":""An integer specifying the maximum number of results to return.""},""properties"":{""type"":""array"",""description"":""An array of strings indicating which properties of the objects should be included in the search…"",""items"":{""type"":""string""}},""query"":{""type"":""string"",""description"":""A string representing a search query to filter objects based on their properties.""},""sorts"":{""type"":""array"",""description"":""An array of strings specifying the properties by which the search results should be sorted."",""items"":{""type"":""string""}}},""required"":[""after"",""filterGroups"",""limit"",""properties"",""sorts""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""get_goal_target"",""endpoint"":""/crm/objects/2026-09/goal_targets/{goalTargetId}"",""method"":""GET"",""outcome"":""Get goal target. Read an Object identified by {goalTargetId}."",""domain"":""goal_targets"",""requiredParams"":[""goalTargetId""],""optionalParams"":[""archived"",""associations"",""idProperty"",""properties"",""propertiesWithHistory""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""archived"":{""type"":""boolean"",""description"":""Whether to return only results that have been archived.""},""associations"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma separated list of object types to retrieve associated IDs for.""},""idProperty"":{""type"":""string"",""description"":""The name of a property whose values are unique for this object type""},""properties"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma separated list of the properties to be returned in the response.""},""propertiesWithHistory"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma separated list of the properties to be returned along with their history of previous values.""}}}},""description"":""Replace {goalTargetId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""update_goal_target"",""endpoint"":""/crm/objects/2026-09/goal_targets/{goalTargetId}"",""method"":""PATCH"",""outcome"":""Update goal target. Perform a partial update of an Object identified by {goalTargetId}or optionally a unique…"",""domain"":""goal_targets"",""requiredParams"":[""goalTargetId"",""properties""],""optionalParams"":[""idProperty""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""idProperty"":{""type"":""string"",""description"":""The name of a property whose values are unique for this object type""}}},""body"":{""type"":""object"",""description"":""Represents the input required to update a CRM object, containing an object with property names and…"",""properties"":{""properties"":{""type"":""object"",""description"":""An object containing key-value pairs where each key is a property name and each value is the…""}},""required"":[""properties""]}},""description"":""Replace {goalTargetId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""archive_goal_target"",""endpoint"":""/crm/objects/2026-09/goal_targets/{goalTargetId}"",""method"":""DELETE"",""outcome"":""Archive goal target. Move an Object identified by {goalTargetId} to the recycling bin."",""domain"":""goal_targets"",""requiredParams"":[""goalTargetId""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{},""description"":""Replace {goalTargetId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""list_line_items"",""endpoint"":""/crm/objects/2026-09/line_items"",""method"":""GET"",""outcome"":""List line items. Read a page of objects of a specified type in your HubSpot account."",""domain"":""line_items"",""requiredParams"":[],""optionalParams"":[""after"",""archived"",""associations"",""limit"",""properties"",""propertiesWithHistory""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""after"":{""type"":""string"",""description"":""The paging cursor token of the last successfully read resource will be returned as the…""},""archived"":{""type"":""boolean"",""description"":""Whether to return only results that have been archived.""},""associations"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma separated list of object types to retrieve associated IDs for.""},""limit"":{""type"":""integer"",""description"":""The maximum number of results to display per page.""},""properties"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma separated list of the properties to be returned in the response.""},""propertiesWithHistory"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma separated list of the properties to be returned along with their history of previous values.""}}}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""create_line_item"",""endpoint"":""/crm/objects/2026-09/line_items"",""method"":""POST"",""outcome"":""Create line item. Create a CRM object with the specified properties and return a copy of the object…"",""domain"":""line_items"",""requiredParams"":[""associations"",""properties""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Is the input object used to create a new CRM object, containing the properties to be set and…"",""properties"":{""associations"":{""type"":""array"",""description"":""An array of associations that define relationships between the object being created and other…"",""items"":{""type"":""object"",""description"":""Represents the associations for a specific object in HubSpot, detailing the types of associations…"",""properties"":{""to"":{""type"":""object"",""description"":""Contains the Id of a Public Object""},""types"":{""type"":""array"",""description"":""An array of association specifications that define the types of relationships between the objects."",""items"":{""type"":""object"",""description"":""Defines the type, direction, and details of the relationship between two CRM objects.""}}},""required"":[""to"",""types""]}},""properties"":{""type"":""object"",""description"":""An object containing key-value pairs where keys are property names and values are the corresponding…""}},""required"":[""associations"",""properties""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_archive_line_items"",""endpoint"":""/crm/objects/2026-09/line_items/batch/archive"",""method"":""POST"",""outcome"":""Batch archive line items. Archive a batch of CRM objects by their IDs."",""domain"":""line_items"",""requiredParams"":[""inputs""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Represents a batch input payload containing a list of simple public object IDs."",""properties"":{""inputs"":{""type"":""array"",""description"":""An array of SimplePublicObjectId objects, each representing a unique identifier for a public object…"",""items"":{""type"":""object"",""description"":""Contains the Id of a Public Object"",""properties"":{""id"":{""type"":""string"",""description"":""The unique identifier for the CRM object.""}},""required"":[""id""]}}},""required"":[""inputs""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_create_line_items"",""endpoint"":""/crm/objects/2026-09/line_items/batch/create"",""method"":""POST"",""outcome"":""Batch create line items. Create a batch of CRM objects of a specified type in your HubSpot account."",""domain"":""line_items"",""requiredParams"":[""inputs""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Represents a batch input for creating multiple simple public objects in a single request."",""properties"":{""inputs"":{""type"":""array"",""description"":""An array of SimplePublicObjectBatchInputForCreate objects, each containing the properties and…"",""items"":{""type"":""object"",""description"":""An input object that contains a collection of objects to be created together in a batch."",""properties"":{""associations"":{""type"":""array"",""description"":""An array of associations for the CRM object, where each association specifies the related object…"",""items"":{""type"":""object"",""description"":""Represents the associations for a specific object in HubSpot, detailing the types of associations…""}},""objectWriteTraceId"":{""type"":""string"",""description"":""A string used to trace the write operation for debugging or logging purposes.""},""properties"":{""type"":""object"",""description"":""An object containing key-value pairs representing the properties of the CRM object.""}},""required"":[""associations"",""properties""]}}},""required"":[""inputs""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_read_line_items"",""endpoint"":""/crm/objects/2026-09/line_items/batch/read"",""method"":""POST"",""outcome"":""Batch read line items. Retrieve a batch of CRM objects by their internal IDs or unique property values."",""domain"":""line_items"",""requiredParams"":[""inputs"",""properties"",""propertiesWithHistory""],""optionalParams"":[""archived"",""idProperty""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""archived"":{""type"":""boolean"",""description"":""Whether to return only results that have been archived.""}}},""body"":{""type"":""object"",""description"":""Specifies the input for reading a batch of CRM objects, including arrays of object IDs, requested…"",""properties"":{""idProperty"":{""type"":""string"",""description"":""When using a custom unique value property to retrieve records, the name of the property.""},""inputs"":{""type"":""array"",""description"":""An array of SimplePublicObjectId objects, each containing an ID of a CRM object to be read."",""items"":{""type"":""object"",""description"":""Contains the Id of a Public Object"",""properties"":{""id"":{""type"":""string"",""description"":""The unique identifier for the CRM object.""}},""required"":[""id""]}},""properties"":{""type"":""array"",""description"":""An array of strings representing the names of the properties to be returned in the response."",""items"":{""type"":""string""}},""propertiesWithHistory"":{""type"":""array"",""description"":""An array of strings representing the names of the properties for which the history of previous…"",""items"":{""type"":""string""}}},""required"":[""inputs"",""properties"",""propertiesWithHistory""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_update_line_items"",""endpoint"":""/crm/objects/2026-09/line_items/batch/update"",""method"":""POST"",""outcome"":""Batch update line items. Update a batch of CRM objects in your HubSpot account."",""domain"":""line_items"",""requiredParams"":[""inputs""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Represents a batch input component used to handle multiple simple public objects in a single API…"",""properties"":{""inputs"":{""type"":""array"",""description"":""An array of SimplePublicObjectBatchInput objects, each containing the data for a single object to…"",""items"":{""type"":""object"",""description"":""Contains an array of CRM object records to be processed in a batch operation, each defined by their…"",""properties"":{""id"":{""type"":""string"",""description"":""The id to be updated. This can be the object id, or the unique property value of the idProperty…""},""idProperty"":{""type"":""string"",""description"":""The name of a property whose values are unique for this object""},""objectWriteTraceId"":{""type"":""string"",""description"":""A string used to trace the write operations for the object, useful for debugging and tracking…""},""properties"":{""type"":""object"",""description"":""An object containing key-value pairs representing the properties of the CRM object.""}},""required"":[""id"",""properties""]}}},""required"":[""inputs""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_upsert_line_items"",""endpoint"":""/crm/objects/2026-09/line_items/batch/upsert"",""method"":""POST"",""outcome"":""Batch upsert line items. Create or update a batch of CRM objects by their unique property values."",""domain"":""line_items"",""requiredParams"":[""inputs""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Represents a batch input operation for upserting simple public objects in HubSpot."",""properties"":{""inputs"":{""type"":""array"",""description"":""An array of SimplePublicObjectBatchInputUpsert objects, each containing the properties and…"",""items"":{""type"":""object"",""description"":""Represents an object used in batch upsert operations, containing an object’s unique identifier, its…"",""properties"":{""id"":{""type"":""string"",""description"":""A string representing the unique identifier for the object.""},""idProperty"":{""type"":""string"",""description"":""The name of a property whose values are unique for this object""},""objectWriteTraceId"":{""type"":""string"",""description"":""A string used to trace the write operations for the object, useful for debugging and tracking…""},""properties"":{""type"":""object"",""description"":""An object containing key-value pairs representing the properties of the CRM object.""}},""required"":[""id"",""properties""]}}},""required"":[""inputs""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""search_line_items"",""endpoint"":""/crm/objects/2026-09/line_items/search"",""method"":""POST"",""outcome"":""Search line items. Search for CRM objects of a specified type using various filters and criteria."",""domain"":""line_items"",""requiredParams"":[""after"",""filterGroups"",""limit"",""properties"",""sorts""],""optionalParams"":[""query""],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Describes a search request"",""properties"":{""after"":{""type"":""string"",""description"":""A string representing the paging cursor token for fetching the next set of results in a paginated…""},""filterGroups"":{""type"":""array"",""description"":""An array of filter groups used to specify the search criteria."",""items"":{""type"":""object"",""description"":""Represents a group of filters used to query data within HubSpot."",""properties"":{""filters"":{""type"":""array"",""description"":""An array of Filter objects that define the criteria for the search."",""items"":{""type"":""object"",""description"":""Defines a single condition for searching CRM objects, specifying the property to filter on, the…""}}},""required"":[""filters""]}},""limit"":{""type"":""integer"",""format"":""int32"",""description"":""An integer specifying the maximum number of results to return per page.""},""properties"":{""type"":""array"",""description"":""An array of strings indicating which properties of the objects should be returned in the search…"",""items"":{""type"":""string""}},""query"":{""type"":""string"",""description"":""A string representing a search query to filter the objects based on specific criteria.""},""sorts"":{""type"":""array"",""description"":""An array of strings specifying the properties by which the search results should be sorted."",""items"":{""type"":""string""}}},""required"":[""after"",""filterGroups"",""limit"",""properties"",""sorts""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""get_line_item"",""endpoint"":""/crm/objects/2026-09/line_items/{lineItemId}"",""method"":""GET"",""outcome"":""Get line item. Read an object identified by objectId in your HubSpot account."",""domain"":""line_items"",""requiredParams"":[""lineItemId""],""optionalParams"":[""archived"",""associations"",""idProperty"",""properties"",""propertiesWithHistory""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""archived"":{""type"":""boolean"",""description"":""Whether to return only results that have been archived.""},""associations"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma separated list of object types to retrieve associated IDs for.""},""idProperty"":{""type"":""string"",""description"":""The name of a property whose values are unique for this object type""},""properties"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma separated list of the properties to be returned in the response.""},""propertiesWithHistory"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma separated list of the properties to be returned along with their history of previous values.""}}}},""description"":""Replace {lineItemId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""update_line_item"",""endpoint"":""/crm/objects/2026-09/line_items/{lineItemId}"",""method"":""PATCH"",""outcome"":""Update line item. Perform a partial update of an Object identified by {objectId}."",""domain"":""line_items"",""requiredParams"":[""lineItemId"",""properties""],""optionalParams"":[""idProperty""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""idProperty"":{""type"":""string"",""description"":""The name of a property whose values are unique for this object type""}}},""body"":{""type"":""object"",""description"":""Represents the input required to update a CRM object, containing an object with property names and…"",""properties"":{""properties"":{""type"":""object"",""description"":""An object containing key-value pairs where keys are property names and values are the new property…""}},""required"":[""properties""]}},""description"":""Replace {lineItemId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""archive_line_item"",""endpoint"":""/crm/objects/2026-09/line_items/{lineItemId}"",""method"":""DELETE"",""outcome"":""Archive line item. Move an Object identified by {objectId} to the recycling bin."",""domain"":""line_items"",""requiredParams"":[""lineItemId""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{},""description"":""Replace {lineItemId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""list_products"",""endpoint"":""/crm/objects/2026-09/products"",""method"":""GET"",""outcome"":""List products. Retrieve a page of CRM objects of a specified type."",""domain"":""products"",""requiredParams"":[],""optionalParams"":[""after"",""archived"",""associations"",""limit"",""properties"",""propertiesWithHistory""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""after"":{""type"":""string"",""description"":""The paging cursor token of the last successfully read resource will be returned as the…""},""archived"":{""type"":""boolean"",""description"":""Whether to return only results that have been archived.""},""associations"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma separated list of object types to retrieve associated IDs for.""},""limit"":{""type"":""integer"",""description"":""The maximum number of results to display per page.""},""properties"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma separated list of the properties to be returned in the response.""},""propertiesWithHistory"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma separated list of the properties to be returned along with their history of previous values.""}}}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""create_product"",""endpoint"":""/crm/objects/2026-09/products"",""method"":""POST"",""outcome"":""Create product. Create a CRM object with the specified properties and return a copy of the object…"",""domain"":""products"",""requiredParams"":[""associations"",""properties""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Is the input object used to create a new CRM object, containing the properties to be set and…"",""properties"":{""associations"":{""type"":""array"",""description"":""An array of associations that link this object to other objects."",""items"":{""type"":""object"",""description"":""Represents the associations for a specific object in HubSpot, detailing the types of associations…"",""properties"":{""to"":{""type"":""object"",""description"":""Contains the Id of a Public Object""},""types"":{""type"":""array"",""description"":""An array of association specifications, each defining the type of relationship between the objects."",""items"":{""type"":""object"",""description"":""Defines the type, direction, and details of the relationship between two CRM objects.""}}},""required"":[""to"",""types""]}},""properties"":{""type"":""object"",""description"":""An object containing key-value pairs where each key is a property name and each value is the…""}},""required"":[""associations"",""properties""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_archive_products"",""endpoint"":""/crm/objects/2026-09/products/batch/archive"",""method"":""POST"",""outcome"":""Batch archive products. Archive a batch of CRM objects by their IDs."",""domain"":""products"",""requiredParams"":[""inputs""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Represents a batch input payload containing a list of simple public object IDs."",""properties"":{""inputs"":{""type"":""array"",""description"":""An array of SimplePublicObjectId objects, each representing the ID of a public object to be…"",""items"":{""type"":""object"",""description"":""Contains the Id of a Public Object"",""properties"":{""id"":{""type"":""string"",""description"":""The unique identifier for the CRM object, represented as a string.""}},""required"":[""id""]}}},""required"":[""inputs""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_create_products"",""endpoint"":""/crm/objects/2026-09/products/batch/create"",""method"":""POST"",""outcome"":""Batch create products. Create a batch of CRM objects with the specified properties."",""domain"":""products"",""requiredParams"":[""inputs""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Represents a batch input for creating multiple simple public objects in a single request."",""properties"":{""inputs"":{""type"":""array"",""description"":""An array of SimplePublicObjectBatchInputForCreate objects, each containing the properties and…"",""items"":{""type"":""object"",""description"":""An input object that contains a collection of objects to be created together in a batch."",""properties"":{""associations"":{""type"":""array"",""description"":""An array of associations that define relationships between the CRM objects being created and other…"",""items"":{""type"":""object"",""description"":""Represents the associations for a specific object in HubSpot, detailing the types of associations…""}},""objectWriteTraceId"":{""type"":""string"",""description"":""A string used to trace the write operation for debugging or logging purposes.""},""properties"":{""type"":""object"",""description"":""An object containing key-value pairs where keys are property names and values are the corresponding…""}},""required"":[""associations"",""properties""]}}},""required"":[""inputs""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_read_products"",""endpoint"":""/crm/objects/2026-09/products/batch/read"",""method"":""POST"",""outcome"":""Batch read products. Read a batch of CRM objects by their internal IDs or unique property values."",""domain"":""products"",""requiredParams"":[""inputs"",""properties"",""propertiesWithHistory""],""optionalParams"":[""archived"",""idProperty""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""archived"":{""type"":""boolean"",""description"":""Whether to return only results that have been archived.""}}},""body"":{""type"":""object"",""description"":""Specifies the input for reading a batch of CRM objects, including arrays of object IDs, requested…"",""properties"":{""idProperty"":{""type"":""string"",""description"":""When using a custom unique value property to retrieve records, the name of the property.""},""inputs"":{""type"":""array"",""description"":""An array of SimplePublicObjectId objects representing the IDs of the objects to be read."",""items"":{""type"":""object"",""description"":""Contains the Id of a Public Object"",""properties"":{""id"":{""type"":""string"",""description"":""The unique identifier for the CRM object, represented as a string.""}},""required"":[""id""]}},""properties"":{""type"":""array"",""description"":""An array of strings representing the properties to be returned in the response."",""items"":{""type"":""string""}},""propertiesWithHistory"":{""type"":""array"",""description"":""An array of strings representing the properties to be returned along with their history of previous…"",""items"":{""type"":""string""}}},""required"":[""inputs"",""properties"",""propertiesWithHistory""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_update_products"",""endpoint"":""/crm/objects/2026-09/products/batch/update"",""method"":""POST"",""outcome"":""Batch update products. Update a batch of CRM objects in your HubSpot account."",""domain"":""products"",""requiredParams"":[""inputs""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Represents a batch input component used to handle multiple simple public objects in a single API…"",""properties"":{""inputs"":{""type"":""array"",""description"":""An array of SimplePublicObjectBatchInput items, each containing the properties and identifiers…"",""items"":{""type"":""object"",""description"":""Contains an array of CRM object records to be processed in a batch operation, each defined by their…"",""properties"":{""id"":{""type"":""string"",""description"":""The id to be updated. This can be the object id, or the unique property value of the idProperty…""},""idProperty"":{""type"":""string"",""description"":""The name of a property whose values are unique for this object""},""objectWriteTraceId"":{""type"":""string"",""description"":""A string used to trace the write operations for the objects in the batch, useful for debugging and…""},""properties"":{""type"":""object"",""description"":""An object containing key-value pairs where each key is a property name and each value is the…""}},""required"":[""id"",""properties""]}}},""required"":[""inputs""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_upsert_products"",""endpoint"":""/crm/objects/2026-09/products/batch/upsert"",""method"":""POST"",""outcome"":""Batch upsert products. Create or update a batch of CRM objects by unique property values."",""domain"":""products"",""requiredParams"":[""inputs""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Represents a batch input operation for upserting simple public objects in HubSpot."",""properties"":{""inputs"":{""type"":""array"",""description"":""An array of SimplePublicObjectBatchInputUpsert objects."",""items"":{""type"":""object"",""description"":""Represents an object used in batch upsert operations, containing an object’s unique identifier, its…"",""properties"":{""id"":{""type"":""string"",""description"":""A string representing the unique identifier of the CRM object.""},""idProperty"":{""type"":""string"",""description"":""The name of a property whose values are unique for this object""},""objectWriteTraceId"":{""type"":""string"",""description"":""A string identifier used for tracing the write operation of the object.""},""properties"":{""type"":""object"",""description"":""An object containing key-value pairs representing the properties of the CRM object.""}},""required"":[""id"",""properties""]}}},""required"":[""inputs""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""search_products"",""endpoint"":""/crm/objects/2026-09/products/search"",""method"":""POST"",""outcome"":""Search products. Search for CRM objects of a specified type using various filters and criteria."",""domain"":""products"",""requiredParams"":[""after"",""filterGroups"",""limit"",""properties"",""sorts""],""optionalParams"":[""query""],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Describes a search request"",""properties"":{""after"":{""type"":""string"",""description"":""A string representing the paging cursor token to retrieve results after a specific point.""},""filterGroups"":{""type"":""array"",""description"":""An array of filter groups used to refine the search results."",""items"":{""type"":""object"",""description"":""Represents a group of filters used to query data within HubSpot."",""properties"":{""filters"":{""type"":""array"",""description"":""An array of filter objects that define the criteria for the search."",""items"":{""type"":""object"",""description"":""Defines a single condition for searching CRM objects, specifying the property to filter on, the…""}}},""required"":[""filters""]}},""limit"":{""type"":""integer"",""format"":""int32"",""description"":""An integer indicating the maximum number of results to return.""},""properties"":{""type"":""array"",""description"":""An array of strings specifying which properties of the objects should be returned in the search…"",""items"":{""type"":""string""}},""query"":{""type"":""string"",""description"":""A string representing the search query to be applied.""},""sorts"":{""type"":""array"",""description"":""An array of strings specifying the sorting order of the search results."",""items"":{""type"":""string""}}},""required"":[""after"",""filterGroups"",""limit"",""properties"",""sorts""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""get_product"",""endpoint"":""/crm/objects/2026-09/products/{productId}"",""method"":""GET"",""outcome"":""Get product. Read an object identified by objectId."",""domain"":""products"",""requiredParams"":[""productId""],""optionalParams"":[""archived"",""associations"",""idProperty"",""properties"",""propertiesWithHistory""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""archived"":{""type"":""boolean"",""description"":""Whether to return only results that have been archived.""},""associations"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma separated list of object types to retrieve associated IDs for.""},""idProperty"":{""type"":""string"",""description"":""The name of a property whose values are unique for this object type""},""properties"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma separated list of the properties to be returned in the response.""},""propertiesWithHistory"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma separated list of the properties to be returned along with their history of previous values.""}}}},""description"":""Replace {productId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""update_product"",""endpoint"":""/crm/objects/2026-09/products/{productId}"",""method"":""PATCH"",""outcome"":""Update product. Perform a partial update of an Object identified by {objectId}."",""domain"":""products"",""requiredParams"":[""productId"",""properties""],""optionalParams"":[""idProperty""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""idProperty"":{""type"":""string"",""description"":""The name of a property whose values are unique for this object type""}}},""body"":{""type"":""object"",""description"":""Represents the input required to update a CRM object, containing an object with property names and…"",""properties"":{""properties"":{""type"":""object"",""description"":""An object containing key-value pairs where keys are property names and values are the corresponding…""}},""required"":[""properties""]}},""description"":""Replace {productId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""archive_product"",""endpoint"":""/crm/objects/2026-09/products/{productId}"",""method"":""DELETE"",""outcome"":""Archive product. Move an Object identified by {objectId} to the recycling bin."",""domain"":""products"",""requiredParams"":[""productId""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{},""description"":""Replace {productId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""list_quotes"",""endpoint"":""/crm/objects/2026-09/quotes"",""method"":""GET"",""outcome"":""List quotes. Read a page of quotes. Control what is returned via the properties query param."",""domain"":""quotes"",""requiredParams"":[],""optionalParams"":[""after"",""archived"",""associations"",""limit"",""properties"",""propertiesWithHistory""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""after"":{""type"":""string"",""description"":""The paging cursor token of the last successfully read resource will be returned as the…""},""archived"":{""type"":""boolean"",""description"":""Whether to return only results that have been archived.""},""associations"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma separated list of object types to retrieve associated IDs for.""},""limit"":{""type"":""integer"",""description"":""The maximum number of results to display per page.""},""properties"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma separated list of the properties to be returned in the response.""},""propertiesWithHistory"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma separated list of the properties to be returned along with their history of previous values.""}}}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""create_quote"",""endpoint"":""/crm/objects/2026-09/quotes"",""method"":""POST"",""outcome"":""Create quote. Create a quote with the given properties and return a copy of the object, including the…"",""domain"":""quotes"",""requiredParams"":[""associations"",""properties""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Is the input object used to create a new CRM object, containing the properties to be set and…"",""properties"":{""associations"":{""type"":""array"",""description"":""An array of associations that link this object to other objects."",""items"":{""type"":""object"",""description"":""Represents the associations for a specific object in HubSpot, detailing the types of associations…"",""properties"":{""to"":{""type"":""object"",""description"":""Contains the Id of a Public Object""},""types"":{""type"":""array"",""description"":""An array of association specifications that define the types of relationships between the objects."",""items"":{""type"":""object"",""description"":""Defines the type, direction, and details of the relationship between two CRM objects.""}}},""required"":[""to"",""types""]}},""properties"":{""type"":""object"",""description"":""An object containing key-value pairs where keys are property names and values are the corresponding…""}},""required"":[""associations"",""properties""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_archive_quotes"",""endpoint"":""/crm/objects/2026-09/quotes/batch/archive"",""method"":""POST"",""outcome"":""Batch archive quotes. Archive multiple quotes by their IDs in a single request, effectively moving them to the…"",""domain"":""quotes"",""requiredParams"":[""inputs""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Represents a batch input payload containing a list of simple public object IDs."",""properties"":{""inputs"":{""type"":""array"",""description"":""An array of SimplePublicObjectId objects, each representing a unique identifier for a CRM object."",""items"":{""type"":""object"",""description"":""Contains the Id of a Public Object"",""properties"":{""id"":{""type"":""string"",""description"":""The unique identifier for the object, represented as a string.""}},""required"":[""id""]}}},""required"":[""inputs""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_create_quotes"",""endpoint"":""/crm/objects/2026-09/quotes/batch/create"",""method"":""POST"",""outcome"":""Batch create quotes. Create multiple quotes in a single request by providing a batch of quote objects, each…"",""domain"":""quotes"",""requiredParams"":[""inputs""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Represents a batch input for creating multiple simple public objects in a single request."",""properties"":{""inputs"":{""type"":""array"",""description"":""An array of SimplePublicObjectBatchInputForCreate objects, each containing the properties and…"",""items"":{""type"":""object"",""description"":""An input object that contains a collection of objects to be created together in a batch."",""properties"":{""associations"":{""type"":""array"",""description"":""An array of associations for the objects being created."",""items"":{""type"":""object"",""description"":""Represents the associations for a specific object in HubSpot, detailing the types of associations…""}},""objectWriteTraceId"":{""type"":""string"",""description"":""A string used to trace the write operation for debugging or logging purposes.""},""properties"":{""type"":""object"",""description"":""An object containing key-value pairs where each key is a property name and each value is the…""}},""required"":[""associations"",""properties""]}}},""required"":[""inputs""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_read_quotes"",""endpoint"":""/crm/objects/2026-09/quotes/batch/read"",""method"":""POST"",""outcome"":""Batch read quotes. Retrieve records by record ID or include the idProperty parameter to retrieve records by…"",""domain"":""quotes"",""requiredParams"":[""inputs"",""properties"",""propertiesWithHistory""],""optionalParams"":[""archived"",""idProperty""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""archived"":{""type"":""boolean"",""description"":""Whether to return only results that have been archived.""}}},""body"":{""type"":""object"",""description"":""Specifies the input for reading a batch of CRM objects, including arrays of object IDs, requested…"",""properties"":{""idProperty"":{""type"":""string"",""description"":""When using a custom unique value property to retrieve records, the name of the property.""},""inputs"":{""type"":""array"",""description"":""An array of objects, each containing an 'id' field, representing the CRM objects to be read."",""items"":{""type"":""object"",""description"":""Contains the Id of a Public Object"",""properties"":{""id"":{""type"":""string"",""description"":""The unique identifier for the object, represented as a string.""}},""required"":[""id""]}},""properties"":{""type"":""array"",""description"":""An array of property names to be returned in the response."",""items"":{""type"":""string""}},""propertiesWithHistory"":{""type"":""array"",""description"":""An array of property names for which the history of previous values should be returned."",""items"":{""type"":""string""}}},""required"":[""inputs"",""properties"",""propertiesWithHistory""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_update_quotes"",""endpoint"":""/crm/objects/2026-09/quotes/batch/update"",""method"":""POST"",""outcome"":""Batch update quotes. Update multiple quotes using their internal IDs or unique property values."",""domain"":""quotes"",""requiredParams"":[""inputs""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Represents a batch input component used to handle multiple simple public objects in a single API…"",""properties"":{""inputs"":{""type"":""array"",""description"":""An array of SimplePublicObjectBatchInput items, each containing the properties and optional…"",""items"":{""type"":""object"",""description"":""Contains an array of CRM object records to be processed in a batch operation, each defined by their…"",""properties"":{""id"":{""type"":""string"",""description"":""The id to be updated. This can be the object id, or the unique property value of the idProperty…""},""idProperty"":{""type"":""string"",""description"":""The name of a property whose values are unique for this object""},""objectWriteTraceId"":{""type"":""string"",""description"":""A string used to trace the write operations for the object.""},""properties"":{""type"":""object"",""description"":""An object containing key-value pairs where the key is the property name and the value is the…""}},""required"":[""id"",""properties""]}}},""required"":[""inputs""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_upsert_quotes"",""endpoint"":""/crm/objects/2026-09/quotes/batch/upsert"",""method"":""POST"",""outcome"":""Batch upsert quotes. Create or update records identified by a unique property value as specified by the…"",""domain"":""quotes"",""requiredParams"":[""inputs""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Represents a batch input operation for upserting simple public objects in HubSpot."",""properties"":{""inputs"":{""type"":""array"",""description"":""An array of objects, each containing the data for a CRM object to be created or updated."",""items"":{""type"":""object"",""description"":""Represents an object used in batch upsert operations, containing an object’s unique identifier, its…"",""properties"":{""id"":{""type"":""string"",""description"":""A string representing the unique identifier of the CRM object.""},""idProperty"":{""type"":""string"",""description"":""The name of a property whose values are unique for this object""},""objectWriteTraceId"":{""type"":""string"",""description"":""A string used to trace the write operation of the object.""},""properties"":{""type"":""object"",""description"":""An object containing key-value pairs representing the properties of the CRM object.""}},""required"":[""id"",""properties""]}}},""required"":[""inputs""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""search_quotes"",""endpoint"":""/crm/objects/2026-09/quotes/search"",""method"":""POST"",""outcome"":""Search quotes. Execute a search for quotes based on the criteria defined in the request body, such as…"",""domain"":""quotes"",""requiredParams"":[""after"",""filterGroups"",""limit"",""properties"",""sorts""],""optionalParams"":[""query""],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Describes a search request"",""properties"":{""after"":{""type"":""string"",""description"":""A string representing the paging cursor token to retrieve the next set of results.""},""filterGroups"":{""type"":""array"",""description"":""An array of filter groups used to specify the criteria for the search."",""items"":{""type"":""object"",""description"":""Represents a group of filters used to query data within HubSpot."",""properties"":{""filters"":{""type"":""array"",""description"":""An array of filter objects that define the conditions for the search."",""items"":{""type"":""object"",""description"":""Defines a single condition for searching CRM objects, specifying the property to filter on, the…""}}},""required"":[""filters""]}},""limit"":{""type"":""integer"",""format"":""int32"",""description"":""An integer specifying the maximum number of results to return.""},""properties"":{""type"":""array"",""description"":""An array of strings specifying the properties to be returned in the search results."",""items"":{""type"":""string""}},""query"":{""type"":""string"",""description"":""A string representing the search query to be applied across the specified properties.""},""sorts"":{""type"":""array"",""description"":""An array of strings indicating the fields and order by which the search results should be sorted."",""items"":{""type"":""string""}}},""required"":[""after"",""filterGroups"",""limit"",""properties"",""sorts""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""get_quote"",""endpoint"":""/crm/objects/2026-09/quotes/{quoteId}"",""method"":""GET"",""outcome"":""Get quote. Read an Object identified by {quoteId}."",""domain"":""quotes"",""requiredParams"":[""quoteId""],""optionalParams"":[""archived"",""associations"",""idProperty"",""properties"",""propertiesWithHistory""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""archived"":{""type"":""boolean"",""description"":""Whether to return only results that have been archived.""},""associations"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma separated list of object types to retrieve associated IDs for.""},""idProperty"":{""type"":""string"",""description"":""The name of a property whose values are unique for this object type""},""properties"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma separated list of the properties to be returned in the response.""},""propertiesWithHistory"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma separated list of the properties to be returned along with their history of previous values.""}}}},""description"":""Replace {quoteId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""update_quote"",""endpoint"":""/crm/objects/2026-09/quotes/{quoteId}"",""method"":""PATCH"",""outcome"":""Update quote. Perform a partial update of an Object identified by {quoteId}or optionally a unique…"",""domain"":""quotes"",""requiredParams"":[""quoteId"",""properties""],""optionalParams"":[""idProperty""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""idProperty"":{""type"":""string"",""description"":""The name of a property whose values are unique for this object type""}}},""body"":{""type"":""object"",""description"":""Represents the input required to update a CRM object, containing an object with property names and…"",""properties"":{""properties"":{""type"":""object"",""description"":""An object containing key-value pairs where each key is a property name and each value is the…""}},""required"":[""properties""]}},""description"":""Replace {quoteId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""archive_quote"",""endpoint"":""/crm/objects/2026-09/quotes/{quoteId}"",""method"":""DELETE"",""outcome"":""Archive quote. Move an Object identified by {quoteId} to the recycling bin."",""domain"":""quotes"",""requiredParams"":[""quoteId""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{},""description"":""Replace {quoteId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""list_taxes"",""endpoint"":""/crm/objects/2026-09/taxes"",""method"":""GET"",""outcome"":""List taxes. Read a page of CRM objects of a specified type."",""domain"":""taxes"",""requiredParams"":[],""optionalParams"":[""after"",""archived"",""associations"",""limit"",""properties"",""propertiesWithHistory""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""after"":{""type"":""string"",""description"":""The paging cursor token of the last successfully read resource will be returned as the…""},""archived"":{""type"":""boolean"",""description"":""Whether to return only results that have been archived.""},""associations"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma separated list of object types to retrieve associated IDs for.""},""limit"":{""type"":""integer"",""description"":""The maximum number of results to display per page.""},""properties"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma separated list of the properties to be returned in the response.""},""propertiesWithHistory"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma separated list of the properties to be returned along with their history of previous values.""}}}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""create_tax"",""endpoint"":""/crm/objects/2026-09/taxes"",""method"":""POST"",""outcome"":""Create tax. Create a CRM object with the specified properties and receive a copy of the object…"",""domain"":""taxes"",""requiredParams"":[""associations"",""properties""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Is the input object used to create a new CRM object, containing the properties to be set and…"",""properties"":{""associations"":{""type"":""array"",""description"":""An array of associations that link the new CRM object to other existing objects."",""items"":{""type"":""object"",""description"":""Represents the associations for a specific object in HubSpot, detailing the types of associations…"",""properties"":{""to"":{""type"":""object"",""description"":""Contains the Id of a Public Object""},""types"":{""type"":""array"",""description"":""An array of association specifications, each defining a type of relationship between the objects."",""items"":{""type"":""object"",""description"":""Defines the type, direction, and details of the relationship between two CRM objects.""}}},""required"":[""to"",""types""]}},""properties"":{""type"":""object"",""description"":""An object containing key-value pairs where each key is a property name and each value is the…""}},""required"":[""associations"",""properties""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_archive_taxes"",""endpoint"":""/crm/objects/2026-09/taxes/batch/archive"",""method"":""POST"",""outcome"":""Batch archive taxes. Archive a batch of CRM objects identified by their IDs."",""domain"":""taxes"",""requiredParams"":[""inputs""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Represents a batch input payload containing a list of simple public object IDs."",""properties"":{""inputs"":{""type"":""array"",""description"":""An array of SimplePublicObjectId objects, each representing a unique identifier for a CRM object."",""items"":{""type"":""object"",""description"":""Contains the Id of a Public Object"",""properties"":{""id"":{""type"":""string"",""description"":""The unique identifier for the object, represented as a string.""}},""required"":[""id""]}}},""required"":[""inputs""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_create_taxes"",""endpoint"":""/crm/objects/2026-09/taxes/batch/create"",""method"":""POST"",""outcome"":""Batch create taxes. Create a batch of CRM objects with the specified properties."",""domain"":""taxes"",""requiredParams"":[""inputs""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Represents a batch input for creating multiple simple public objects in a single request."",""properties"":{""inputs"":{""type"":""array"",""description"":""An array of objects, each representing a simple public object to be created."",""items"":{""type"":""object"",""description"":""An input object that contains a collection of objects to be created together in a batch."",""properties"":{""associations"":{""type"":""array"",""description"":""An array of associations that define relationships between the object being created and other…"",""items"":{""type"":""object"",""description"":""Represents the associations for a specific object in HubSpot, detailing the types of associations…""}},""objectWriteTraceId"":{""type"":""string"",""description"":""A string used to trace the write operation for debugging or logging purposes.""},""properties"":{""type"":""object"",""description"":""An object containing key-value pairs representing the properties of the CRM object to be created.""}},""required"":[""associations"",""properties""]}}},""required"":[""inputs""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_read_taxes"",""endpoint"":""/crm/objects/2026-09/taxes/batch/read"",""method"":""POST"",""outcome"":""Batch read taxes. Retrieve a batch of CRM objects by their internal IDs or unique property values."",""domain"":""taxes"",""requiredParams"":[""inputs"",""properties"",""propertiesWithHistory""],""optionalParams"":[""archived"",""idProperty""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""archived"":{""type"":""boolean"",""description"":""Whether to return only results that have been archived.""}}},""body"":{""type"":""object"",""description"":""Specifies the input for reading a batch of CRM objects, including arrays of object IDs, requested…"",""properties"":{""idProperty"":{""type"":""string"",""description"":""When using a custom unique value property to retrieve records, the name of the property.""},""inputs"":{""type"":""array"",""description"":""An array of SimplePublicObjectId objects, each representing an object to be read."",""items"":{""type"":""object"",""description"":""Contains the Id of a Public Object"",""properties"":{""id"":{""type"":""string"",""description"":""The unique identifier for the object, represented as a string.""}},""required"":[""id""]}},""properties"":{""type"":""array"",""description"":""An array of strings specifying the properties to be returned for each object."",""items"":{""type"":""string""}},""propertiesWithHistory"":{""type"":""array"",""description"":""An array of strings specifying the properties to be returned along with their history of previous…"",""items"":{""type"":""string""}}},""required"":[""inputs"",""properties"",""propertiesWithHistory""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_update_taxes"",""endpoint"":""/crm/objects/2026-09/taxes/batch/update"",""method"":""POST"",""outcome"":""Batch update taxes. Update a batch of CRM objects in your HubSpot account."",""domain"":""taxes"",""requiredParams"":[""inputs""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Represents a batch input component used to handle multiple simple public objects in a single API…"",""properties"":{""inputs"":{""type"":""array"",""description"":""An array of SimplePublicObjectBatchInput objects."",""items"":{""type"":""object"",""description"":""Contains an array of CRM object records to be processed in a batch operation, each defined by their…"",""properties"":{""id"":{""type"":""string"",""description"":""The id to be updated. This can be the object id, or the unique property value of the idProperty…""},""idProperty"":{""type"":""string"",""description"":""The name of a property whose values are unique for this object""},""objectWriteTraceId"":{""type"":""string"",""description"":""An optional string identifier used for tracing the write operation.""},""properties"":{""type"":""object"",""description"":""A map of property names to their values for the CRM object.""}},""required"":[""id"",""properties""]}}},""required"":[""inputs""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_upsert_taxes"",""endpoint"":""/crm/objects/2026-09/taxes/batch/upsert"",""method"":""POST"",""outcome"":""Batch upsert taxes. Create or update a batch of CRM objects by unique property values in your HubSpot account."",""domain"":""taxes"",""requiredParams"":[""inputs""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Represents a batch input operation for upserting simple public objects in HubSpot."",""properties"":{""inputs"":{""type"":""array"",""description"":""An array of SimplePublicObjectBatchInputUpsert items, each representing an object to be created or…"",""items"":{""type"":""object"",""description"":""Represents an object used in batch upsert operations, containing an object’s unique identifier, its…"",""properties"":{""id"":{""type"":""string"",""description"":""A string representing the unique identifier for the object.""},""idProperty"":{""type"":""string"",""description"":""The name of a property whose values are unique for this object""},""objectWriteTraceId"":{""type"":""string"",""description"":""A string used for tracing the write operation, useful for debugging and tracking changes.""},""properties"":{""type"":""object"",""description"":""An object containing key-value pairs representing the properties of the CRM object.""}},""required"":[""id"",""properties""]}}},""required"":[""inputs""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""search_taxes"",""endpoint"":""/crm/objects/2026-09/taxes/search"",""method"":""POST"",""outcome"":""Search taxes. Perform a search on CRM objects of a specified type."",""domain"":""taxes"",""requiredParams"":[""after"",""filterGroups"",""limit"",""properties"",""sorts""],""optionalParams"":[""query""],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Describes a search request"",""properties"":{""after"":{""type"":""string"",""description"":""A string representing the paging cursor token.""},""filterGroups"":{""type"":""array"",""description"":""An array of filter groups used to specify the criteria for filtering search results."",""items"":{""type"":""object"",""description"":""Represents a group of filters used to query data within HubSpot."",""properties"":{""filters"":{""type"":""array"",""description"":""An array of filter objects that define the criteria for the search."",""items"":{""type"":""object"",""description"":""Defines a single condition for searching CRM objects, specifying the property to filter on, the…""}}},""required"":[""filters""]}},""limit"":{""type"":""integer"",""format"":""int32"",""description"":""An integer indicating the maximum number of results to return.""},""properties"":{""type"":""array"",""description"":""An array of strings specifying the properties to be included in the search results."",""items"":{""type"":""string""}},""query"":{""type"":""string"",""description"":""A string representing a search query to match against the CRM objects.""},""sorts"":{""type"":""array"",""description"":""An array of strings that define the sorting order of the search results."",""items"":{""type"":""string""}}},""required"":[""after"",""filterGroups"",""limit"",""properties"",""sorts""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""get_tax"",""endpoint"":""/crm/objects/2026-09/taxes/{taxId}"",""method"":""GET"",""outcome"":""Get tax. Read an object identified by objectId in the specified objectType."",""domain"":""taxes"",""requiredParams"":[""taxId""],""optionalParams"":[""archived"",""associations"",""idProperty"",""properties"",""propertiesWithHistory""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""archived"":{""type"":""boolean"",""description"":""Whether to return only results that have been archived.""},""associations"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma separated list of object types to retrieve associated IDs for.""},""idProperty"":{""type"":""string"",""description"":""The name of a property whose values are unique for this object type""},""properties"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma separated list of the properties to be returned in the response.""},""propertiesWithHistory"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma separated list of the properties to be returned along with their history of previous values.""}}}},""description"":""Replace {taxId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""update_tax"",""endpoint"":""/crm/objects/2026-09/taxes/{taxId}"",""method"":""PATCH"",""outcome"":""Update tax. Perform a partial update of an Object identified by {objectId}."",""domain"":""taxes"",""requiredParams"":[""taxId"",""properties""],""optionalParams"":[""idProperty""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""idProperty"":{""type"":""string"",""description"":""The name of a property whose values are unique for this object type""}}},""body"":{""type"":""object"",""description"":""Represents the input required to update a CRM object, containing an object with property names and…"",""properties"":{""properties"":{""type"":""object"",""description"":""An object containing key-value pairs where keys are property names and values are the corresponding…""}},""required"":[""properties""]}},""description"":""Replace {taxId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""archive_tax"",""endpoint"":""/crm/objects/2026-09/taxes/{taxId}"",""method"":""DELETE"",""outcome"":""Archive tax. Move an Object identified by {objectId} to the recycling bin."",""domain"":""taxes"",""requiredParams"":[""taxId""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{},""description"":""Replace {taxId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""list_tickets"",""endpoint"":""/crm/objects/2026-09/tickets"",""method"":""GET"",""outcome"":""List tickets. Read a page of objects of a specified type in your HubSpot account."",""domain"":""tickets"",""requiredParams"":[],""optionalParams"":[""after"",""archived"",""associations"",""limit"",""properties"",""propertiesWithHistory""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""after"":{""type"":""string"",""description"":""The paging cursor token of the last successfully read resource will be returned as the…""},""archived"":{""type"":""boolean"",""description"":""Whether to return only results that have been archived.""},""associations"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma separated list of object types to retrieve associated IDs for.""},""limit"":{""type"":""integer"",""description"":""The maximum number of results to display per page.""},""properties"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma separated list of the properties to be returned in the response.""},""propertiesWithHistory"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma separated list of the properties to be returned along with their history of previous values.""}}}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""create_ticket"",""endpoint"":""/crm/objects/2026-09/tickets"",""method"":""POST"",""outcome"":""Create ticket. Create a CRM object with the specified properties and return a copy of the object…"",""domain"":""tickets"",""requiredParams"":[""associations"",""properties""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Is the input object used to create a new CRM object, containing the properties to be set and…"",""properties"":{""associations"":{""type"":""array"",""description"":""An array of associations that link this object to other objects."",""items"":{""type"":""object"",""description"":""Represents the associations for a specific object in HubSpot, detailing the types of associations…"",""properties"":{""to"":{""type"":""object"",""description"":""Contains the Id of a Public Object""},""types"":{""type"":""array"",""description"":""An array of association specifications that define the types of associations between the objects."",""items"":{""type"":""object"",""description"":""Defines the type, direction, and details of the relationship between two CRM objects.""}}},""required"":[""to"",""types""]}},""properties"":{""type"":""object"",""description"":""An object containing key-value pairs where keys are property names and values are the property…""}},""required"":[""associations"",""properties""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_archive_tickets"",""endpoint"":""/crm/objects/2026-09/tickets/batch/archive"",""method"":""POST"",""outcome"":""Batch archive tickets. Archive a batch of CRM objects identified by their IDs."",""domain"":""tickets"",""requiredParams"":[""inputs""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Represents a batch input payload containing a list of simple public object IDs."",""properties"":{""inputs"":{""type"":""array"",""description"":""An array of simple public object IDs. Each ID is represented by a SimplePublicObjectId object…"",""items"":{""type"":""object"",""description"":""Contains the Id of a Public Object"",""properties"":{""id"":{""type"":""string"",""description"":""The unique identifier for the CRM object, represented as a string.""}},""required"":[""id""]}}},""required"":[""inputs""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_create_tickets"",""endpoint"":""/crm/objects/2026-09/tickets/batch/create"",""method"":""POST"",""outcome"":""Batch create tickets. Create a batch of CRM objects with the specified properties."",""domain"":""tickets"",""requiredParams"":[""inputs""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Represents a batch input for creating multiple simple public objects in a single request."",""properties"":{""inputs"":{""type"":""array"",""description"":""An array of SimplePublicObjectBatchInputForCreate objects, each containing the properties and…"",""items"":{""type"":""object"",""description"":""An input object that contains a collection of objects to be created together in a batch."",""properties"":{""associations"":{""type"":""array"",""description"":""An array of associations for the objects being created."",""items"":{""type"":""object"",""description"":""Represents the associations for a specific object in HubSpot, detailing the types of associations…""}},""objectWriteTraceId"":{""type"":""string"",""description"":""A string used to trace the write operation for the objects being created.""},""properties"":{""type"":""object"",""description"":""An object containing key-value pairs where keys are property names and values are the corresponding…""}},""required"":[""associations"",""properties""]}}},""required"":[""inputs""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_read_tickets"",""endpoint"":""/crm/objects/2026-09/tickets/batch/read"",""method"":""POST"",""outcome"":""Batch read tickets. Retrieve a batch of CRM objects by their internal IDs or unique property values."",""domain"":""tickets"",""requiredParams"":[""inputs"",""properties"",""propertiesWithHistory""],""optionalParams"":[""archived"",""idProperty""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""archived"":{""type"":""boolean"",""description"":""Whether to return only results that have been archived.""}}},""body"":{""type"":""object"",""description"":""Specifies the input for reading a batch of CRM objects, including arrays of object IDs, requested…"",""properties"":{""idProperty"":{""type"":""string"",""description"":""When using a custom unique value property to retrieve records, the name of the property.""},""inputs"":{""type"":""array"",""description"":""An array of SimplePublicObjectId objects, each representing an object to be read by its ID."",""items"":{""type"":""object"",""description"":""Contains the Id of a Public Object"",""properties"":{""id"":{""type"":""string"",""description"":""The unique identifier for the CRM object, represented as a string.""}},""required"":[""id""]}},""properties"":{""type"":""array"",""description"":""An array of strings specifying the properties to be returned for each object."",""items"":{""type"":""string""}},""propertiesWithHistory"":{""type"":""array"",""description"":""An array of strings specifying the properties to be returned along with their history of previous…"",""items"":{""type"":""string""}}},""required"":[""inputs"",""properties"",""propertiesWithHistory""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_update_tickets"",""endpoint"":""/crm/objects/2026-09/tickets/batch/update"",""method"":""POST"",""outcome"":""Batch update tickets. Update a batch of CRM objects in your HubSpot account."",""domain"":""tickets"",""requiredParams"":[""inputs""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Represents a batch input component used to handle multiple simple public objects in a single API…"",""properties"":{""inputs"":{""type"":""array"",""description"":""An array of SimplePublicObjectBatchInput items, each representing a CRM object to be updated."",""items"":{""type"":""object"",""description"":""Contains an array of CRM object records to be processed in a batch operation, each defined by their…"",""properties"":{""id"":{""type"":""string"",""description"":""The id to be updated. This can be the object id, or the unique property value of the idProperty…""},""idProperty"":{""type"":""string"",""description"":""The name of a property whose values are unique for this object""},""objectWriteTraceId"":{""type"":""string"",""description"":""A string that serves as a trace identifier for write operations, useful for tracking and debugging…""},""properties"":{""type"":""object"",""description"":""A map of property names to their values, where each property is a string.""}},""required"":[""id"",""properties""]}}},""required"":[""inputs""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_upsert_tickets"",""endpoint"":""/crm/objects/2026-09/tickets/batch/upsert"",""method"":""POST"",""outcome"":""Batch upsert tickets. Create or update a batch of CRM objects by their unique property values."",""domain"":""tickets"",""requiredParams"":[""inputs""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Represents a batch input operation for upserting simple public objects in HubSpot."",""properties"":{""inputs"":{""type"":""array"",""description"":""An array of SimplePublicObjectBatchInputUpsert objects, each containing the properties and unique…"",""items"":{""type"":""object"",""description"":""Represents an object used in batch upsert operations, containing an object’s unique identifier, its…"",""properties"":{""id"":{""type"":""string"",""description"":""A string representing the unique identifier for the CRM object.""},""idProperty"":{""type"":""string"",""description"":""The name of a property whose values are unique for this object""},""objectWriteTraceId"":{""type"":""string"",""description"":""A string used to trace the write operation for the object, useful for debugging or tracking changes.""},""properties"":{""type"":""object"",""description"":""An object containing key-value pairs where keys are property names and values are property values…""}},""required"":[""id"",""properties""]}}},""required"":[""inputs""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""merge_tickets"",""endpoint"":""/crm/objects/2026-09/tickets/merge"",""method"":""POST"",""outcome"":""Merge tickets. Merge two CRM objects of the same type in your HubSpot account."",""domain"":""tickets"",""requiredParams"":[""objectIdToMerge"",""primaryObjectId""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Input data for merging two records."",""properties"":{""objectIdToMerge"":{""type"":""string"",""description"":""The unique identifier of the object that will be merged into the primary object. This is a string.""},""primaryObjectId"":{""type"":""string"",""description"":""The unique identifier of the primary object into which another object will be merged.""}},""required"":[""objectIdToMerge"",""primaryObjectId""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""search_tickets"",""endpoint"":""/crm/objects/2026-09/tickets/search"",""method"":""POST"",""outcome"":""Search tickets. Search for CRM objects of a specified type using various filters and criteria."",""domain"":""tickets"",""requiredParams"":[""after"",""filterGroups"",""limit"",""properties"",""sorts""],""optionalParams"":[""query""],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Describes a search request"",""properties"":{""after"":{""type"":""string"",""description"":""A string used as a paging cursor token to retrieve the next set of results after a given object.""},""filterGroups"":{""type"":""array"",""description"":""An array of filter groups, each containing a set of filters to apply to the search."",""items"":{""type"":""object"",""description"":""Represents a group of filters used to query data within HubSpot."",""properties"":{""filters"":{""type"":""array"",""description"":""An array of filter objects that define the conditions for the search."",""items"":{""type"":""object"",""description"":""Defines a single condition for searching CRM objects, specifying the property to filter on, the…""}}},""required"":[""filters""]}},""limit"":{""type"":""integer"",""format"":""int32"",""description"":""An integer specifying the maximum number of results to return.""},""properties"":{""type"":""array"",""description"":""An array of strings indicating which properties should be included in the search results."",""items"":{""type"":""string""}},""query"":{""type"":""string"",""description"":""A string used to perform a full-text search across searchable properties.""},""sorts"":{""type"":""array"",""description"":""An array of strings specifying the properties by which the search results should be sorted."",""items"":{""type"":""string""}}},""required"":[""after"",""filterGroups"",""limit"",""properties"",""sorts""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""get_ticket"",""endpoint"":""/crm/objects/2026-09/tickets/{ticketId}"",""method"":""GET"",""outcome"":""Get ticket. Read an object identified by objectId."",""domain"":""tickets"",""requiredParams"":[""ticketId""],""optionalParams"":[""archived"",""associations"",""idProperty"",""properties"",""propertiesWithHistory""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""archived"":{""type"":""boolean"",""description"":""Whether to return only results that have been archived.""},""associations"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma separated list of object types to retrieve associated IDs for.""},""idProperty"":{""type"":""string"",""description"":""The name of a property whose values are unique for this object type""},""properties"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma separated list of the properties to be returned in the response.""},""propertiesWithHistory"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma separated list of the properties to be returned along with their history of previous values.""}}}},""description"":""Replace {ticketId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""update_ticket"",""endpoint"":""/crm/objects/2026-09/tickets/{ticketId}"",""method"":""PATCH"",""outcome"":""Update ticket. Perform a partial update of an Object identified by {objectId}."",""domain"":""tickets"",""requiredParams"":[""ticketId"",""properties""],""optionalParams"":[""idProperty""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""idProperty"":{""type"":""string"",""description"":""The name of a property whose values are unique for this object type""}}},""body"":{""type"":""object"",""description"":""Represents the input required to update a CRM object, containing an object with property names and…"",""properties"":{""properties"":{""type"":""object"",""description"":""An object containing key-value pairs where each key is a property name and each value is the…""}},""required"":[""properties""]}},""description"":""Replace {ticketId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""archive_ticket"",""endpoint"":""/crm/objects/2026-09/tickets/{ticketId}"",""method"":""DELETE"",""outcome"":""Archive ticket. Move an object identified by {objectId} to the recycling bin."",""domain"":""tickets"",""requiredParams"":[""ticketId""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{},""description"":""Replace {ticketId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""list_records"",""endpoint"":""/crm/objects/2026-09/{objectType}"",""method"":""GET"",""outcome"":""List records. Read a page of objects of a specified type in your HubSpot account."",""domain"":""records"",""requiredParams"":[""objectType""],""optionalParams"":[""after"",""archived"",""associations"",""limit"",""properties"",""propertiesWithHistory""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""after"":{""type"":""string"",""description"":""A cursor token for pagination. Use the value from the previous response's paging.next.after field.""},""archived"":{""type"":""boolean"",""description"":""Whether to include archived records in the response. Defaults to false.""},""associations"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma-separated list of object types to retrieve associated IDs for.""},""limit"":{""type"":""integer"",""description"":""The maximum number of results to display per page. Defaults to 10.""},""properties"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma-separated list of property names to include in the response.""},""propertiesWithHistory"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma-separated list of properties to include in the response along with their history of…""}}}},""description"":""Replace {objectType} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""create_record"",""endpoint"":""/crm/objects/2026-09/{objectType}"",""method"":""POST"",""outcome"":""Create record. Create a CRM object with the specified properties and return a copy of the object…"",""domain"":""records"",""requiredParams"":[""objectType"",""associations"",""properties""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Is the input object used to create a new CRM object, containing the properties to be set and…"",""properties"":{""associations"":{""type"":""array"",""description"":""An array of associations that link the new CRM object to other existing objects."",""items"":{""type"":""object"",""description"":""Represents the associations for a specific object in HubSpot, detailing the types of associations…"",""properties"":{""to"":{""type"":""object"",""description"":""Contains the Id of a Public Object""},""types"":{""type"":""array"",""description"":""An array of association specifications, each detailing the type of association between the objects."",""items"":{""type"":""object"",""description"":""Defines the type, direction, and details of the relationship between two CRM objects.""}}},""required"":[""to"",""types""]}},""properties"":{""type"":""object"",""description"":""An object containing key-value pairs where each key is a property name and each value is the…""}},""required"":[""associations"",""properties""]}},""description"":""Replace {objectType} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_archive_records"",""endpoint"":""/crm/objects/2026-09/{objectType}/batch/archive"",""method"":""POST"",""outcome"":""Batch archive records. Archive a batch of CRM objects identified by their IDs."",""domain"":""records"",""requiredParams"":[""objectType"",""inputs""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Represents a batch input payload containing a list of simple public object IDs."",""properties"":{""inputs"":{""type"":""array"",""description"":""An array of SimplePublicObjectId objects, each containing an ID of a CRM object."",""items"":{""type"":""object"",""description"":""Contains the Id of a Public Object"",""properties"":{""id"":{""type"":""string"",""description"":""The unique identifier for the object, represented as a string.""}},""required"":[""id""]}}},""required"":[""inputs""]}},""description"":""Replace {objectType} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_create_records"",""endpoint"":""/crm/objects/2026-09/{objectType}/batch/create"",""method"":""POST"",""outcome"":""Batch create records. Create a batch of CRM objects for a specified object type in HubSpot."",""domain"":""records"",""requiredParams"":[""objectType"",""inputs""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Represents a batch input for creating multiple simple public objects in a single request."",""properties"":{""inputs"":{""type"":""array"",""description"":""An array of objects to be created, each represented by a SimplePublicObjectBatchInputForCreate…"",""items"":{""type"":""object"",""description"":""An input object that contains a collection of objects to be created together in a batch."",""properties"":{""associations"":{""type"":""array"",""description"":""An array of associations that define relationships between the CRM objects being created and other…"",""items"":{""type"":""object"",""description"":""Represents the associations for a specific object in HubSpot, detailing the types of associations…""}},""objectWriteTraceId"":{""type"":""string"",""description"":""A string identifier used to trace the write operation for debugging or logging purposes.""},""properties"":{""type"":""object"",""description"":""An object containing key-value pairs where keys are property names and values are the corresponding…""}},""required"":[""associations"",""properties""]}}},""required"":[""inputs""]}},""description"":""Replace {objectType} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_read_records"",""endpoint"":""/crm/objects/2026-09/{objectType}/batch/read"",""method"":""POST"",""outcome"":""Batch read records. Retrieve a batch of CRM objects by their internal IDs or unique property values."",""domain"":""records"",""requiredParams"":[""objectType"",""inputs"",""properties"",""propertiesWithHistory""],""optionalParams"":[""archived"",""idProperty""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""archived"":{""type"":""boolean"",""description"":""Whether to return only results that have been archived. Defaults to false.""}}},""body"":{""type"":""object"",""description"":""Specifies the input for reading a batch of CRM objects, including arrays of object IDs, requested…"",""properties"":{""idProperty"":{""type"":""string"",""description"":""A string that specifies the name of a property whose values are unique for the object type, used to…""},""inputs"":{""type"":""array"",""description"":""An array of SimplePublicObjectId objects, each containing an ID of an object to be read."",""items"":{""type"":""object"",""description"":""Contains the Id of a Public Object"",""properties"":{""id"":{""type"":""string"",""description"":""The unique identifier for the object, represented as a string.""}},""required"":[""id""]}},""properties"":{""type"":""array"",""description"":""An array of strings representing the properties to be returned in the response for each object."",""items"":{""type"":""string""}},""propertiesWithHistory"":{""type"":""array"",""description"":""An array of strings indicating the properties for which historical values should be returned, along…"",""items"":{""type"":""string""}}},""required"":[""inputs"",""properties"",""propertiesWithHistory""]}},""description"":""Replace {objectType} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_update_records"",""endpoint"":""/crm/objects/2026-09/{objectType}/batch/update"",""method"":""POST"",""outcome"":""Batch update records. Update a batch of CRM objects in your HubSpot account."",""domain"":""records"",""requiredParams"":[""objectType"",""inputs""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Represents a batch input component used to handle multiple simple public objects in a single API…"",""properties"":{""inputs"":{""type"":""array"",""description"":""An array of SimplePublicObjectBatchInput objects, each containing the properties and identifiers…"",""items"":{""type"":""object"",""description"":""Contains an array of CRM object records to be processed in a batch operation, each defined by their…"",""properties"":{""id"":{""type"":""string"",""description"":""A string representing the unique identifier of the CRM object.""},""idProperty"":{""type"":""string"",""description"":""A string representing the name of a property that holds unique values for this object type.""},""objectWriteTraceId"":{""type"":""string"",""description"":""A string identifier used to trace the write operations for the object.""},""properties"":{""type"":""object"",""description"":""An object containing key-value pairs representing the properties of the CRM object.""}},""required"":[""id"",""properties""]}}},""required"":[""inputs""]}},""description"":""Replace {objectType} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_upsert_records"",""endpoint"":""/crm/objects/2026-09/{objectType}/batch/upsert"",""method"":""POST"",""outcome"":""Batch upsert records. Create or update a batch of CRM objects by unique property values."",""domain"":""records"",""requiredParams"":[""objectType"",""inputs""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Represents a batch input operation for upserting simple public objects in HubSpot."",""properties"":{""inputs"":{""type"":""array"",""description"":""An array of SimplePublicObjectBatchInputUpsert objects, each representing an object to be created…"",""items"":{""type"":""object"",""description"":""Represents an object used in batch upsert operations, containing an object’s unique identifier, its…"",""properties"":{""id"":{""type"":""string"",""description"":""A string representing the unique identifier of the object to be upserted.""},""idProperty"":{""type"":""string"",""description"":""A string specifying the name of a property whose values are unique for this object type.""},""objectWriteTraceId"":{""type"":""string"",""description"":""A string used to trace the write operation for debugging or logging purposes.""},""properties"":{""type"":""object"",""description"":""An object containing key-value pairs where keys are property names and values are property values…""}},""required"":[""id"",""properties""]}}},""required"":[""inputs""]}},""description"":""Replace {objectType} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""merge_records"",""endpoint"":""/crm/objects/2026-09/{objectType}/merge"",""method"":""POST"",""outcome"":""Merge records. Merge two CRM objects of the same type into a single object."",""domain"":""records"",""requiredParams"":[""objectType"",""objectIdToMerge"",""primaryObjectId""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Input data for merging two records."",""properties"":{""objectIdToMerge"":{""type"":""string"",""description"":""The unique identifier of the object that will be merged into the primary object. This is a string.""},""primaryObjectId"":{""type"":""string"",""description"":""The unique identifier of the primary object that will remain after the merge. This is a string.""}},""required"":[""objectIdToMerge"",""primaryObjectId""]}},""description"":""Replace {objectType} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""search_records"",""endpoint"":""/crm/objects/2026-09/{objectType}/search"",""method"":""POST"",""outcome"":""Search records. Search CRM objects of a specified type using the provided search criteria."",""domain"":""records"",""requiredParams"":[""objectType"",""after"",""filterGroups"",""limit"",""properties"",""sorts""],""optionalParams"":[""query""],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""description"":""Describes a search request"",""properties"":{""after"":{""type"":""string"",""description"":""A string representing the paging cursor token to retrieve the next set of results.""},""filterGroups"":{""type"":""array"",""description"":""An array of FilterGroup objects that specify the criteria for filtering the search results."",""items"":{""type"":""object"",""description"":""Represents a group of filters used to query data within HubSpot."",""properties"":{""filters"":{""type"":""array"",""description"":""An array of filter objects, each specifying a condition that objects must satisfy."",""items"":{""type"":""object"",""description"":""Defines a single condition for searching CRM objects, specifying the property to filter on, the…""}}},""required"":[""filters""]}},""limit"":{""type"":""integer"",""format"":""int32"",""description"":""An integer indicating the maximum number of results to return.""},""properties"":{""type"":""array"",""description"":""An array of strings specifying which properties of the CRM objects should be included in the search…"",""items"":{""type"":""string""}},""query"":{""type"":""string"",""description"":""A string representing the search query to be applied to the CRM objects.""},""sorts"":{""type"":""array"",""description"":""An array of strings that define the sorting order of the search results."",""items"":{""type"":""string""}}},""required"":[""after"",""filterGroups"",""limit"",""properties"",""sorts""]}},""description"":""Replace {objectType} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""get_record"",""endpoint"":""/crm/objects/2026-09/{objectType}/{objectId}"",""method"":""GET"",""outcome"":""Get record. Read an object identified by objectId."",""domain"":""records"",""requiredParams"":[""objectId"",""objectType""],""optionalParams"":[""archived"",""associations"",""idProperty"",""properties"",""propertiesWithHistory""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""archived"":{""type"":""boolean"",""description"":""Whether to return only results that have been archived. Defaults to false.""},""associations"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma-separated list of object types to retrieve associated IDs for.""},""idProperty"":{""type"":""string"",""description"":""The name of a property whose values are unique for this object type.""},""properties"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma-separated list of the properties to be returned in the response.""},""propertiesWithHistory"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma-separated list of the properties to be returned along with their history of previous values.""}}}},""description"":""Replace {objectType}, {objectId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""update_record"",""endpoint"":""/crm/objects/2026-09/{objectType}/{objectId}"",""method"":""PATCH"",""outcome"":""Update record. Perform a partial update of an object identified by {objectId} in the CRM."",""domain"":""records"",""requiredParams"":[""objectId"",""objectType"",""properties""],""optionalParams"":[""idProperty""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""idProperty"":{""type"":""string"",""description"":""The name of a property whose values are unique for this object type.""}}},""body"":{""type"":""object"",""description"":""Represents the input required to update a CRM object, containing an object with property names and…"",""properties"":{""properties"":{""type"":""object"",""description"":""An object containing key-value pairs where each key is a property name and each value is the…""}},""required"":[""properties""]}},""description"":""Replace {objectType}, {objectId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""archive_record"",""endpoint"":""/crm/objects/2026-09/{objectType}/{objectId}"",""method"":""DELETE"",""outcome"":""Archive record. Move an Object identified by {objectId} to the recycling bin."",""domain"":""records"",""requiredParams"":[""objectId"",""objectType""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{},""description"":""Replace {objectType}, {objectId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""get_all_association_limits"",""endpoint"":""/crm/associations/2026-09/definitions/configurations/all"",""method"":""GET"",""outcome"":""Get all association limits. Returns all user configurations available on a given portal"",""domain"":""associations"",""requiredParams"":[],""optionalParams"":[]},
        {""cid"":""get_association_limits"",""endpoint"":""/crm/associations/2026-09/definitions/configurations/{fromObjectType}/{toObjectType}"",""method"":""GET"",""outcome"":""Get association limits. Returns user configurations on all association definitions between two object types"",""domain"":""associations"",""requiredParams"":[""fromObjectType"",""toObjectType""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{},""description"":""Replace {fromObjectType}, {toObjectType} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""create_association_limits"",""endpoint"":""/crm/associations/2026-09/definitions/configurations/{fromObjectType}/{toObjectType}/batch/create"",""method"":""POST"",""outcome"":""Create association limits. Batch create user configurations between two object types"",""domain"":""associations"",""requiredParams"":[""fromObjectType"",""toObjectType"",""inputs""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""properties"":{""inputs"":{""type"":""array"",""description"":""An array of PublicAssociationDefinitionConfigurationCreateRequest objects, each defining a…"",""items"":{""type"":""object"",""properties"":{""category"":{""type"":""string"",""enum"":[""HUBSPOT_DEFINED"",""INTEGRATOR_DEFINED"",""USER_DEFINED"",""WORK""],""description"":""A string representing the category of the association.""},""maxToObjectIds"":{""type"":""integer"",""format"":""int32"",""description"":""An integer specifying the maximum number of object IDs that can be associated with this…""},""typeId"":{""type"":""integer"",""format"":""int32"",""description"":""An integer that uniquely identifies the type of association being created.""}},""required"":[""category"",""maxToObjectIds"",""typeId""]}}},""required"":[""inputs""]}},""description"":""Replace {fromObjectType}, {toObjectType} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""delete_association_limits"",""endpoint"":""/crm/associations/2026-09/definitions/configurations/{fromObjectType}/{toObjectType}/batch/purge"",""method"":""POST"",""outcome"":""Delete association limits. Batch delete user configurations between two object types"",""domain"":""associations"",""requiredParams"":[""fromObjectType"",""toObjectType"",""inputs""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""properties"":{""inputs"":{""type"":""array"",""description"":""An array of PublicAssociationSpec objects, each specifying the details of an association to be…"",""items"":{""type"":""object"",""properties"":{""category"":{""type"":""string"",""description"":""A string indicating the category of the association.""},""typeId"":{""type"":""integer"",""format"":""int32"",""description"":""An integer representing the unique identifier for the association type.""}},""required"":[""category"",""typeId""]}}},""required"":[""inputs""]}},""description"":""Replace {fromObjectType}, {toObjectType} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""update_association_limits"",""endpoint"":""/crm/associations/2026-09/definitions/configurations/{fromObjectType}/{toObjectType}/batch/update"",""method"":""POST"",""outcome"":""Update association limits. Batch update user configurations between two object types"",""domain"":""associations"",""requiredParams"":[""fromObjectType"",""toObjectType"",""inputs""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""properties"":{""inputs"":{""type"":""array"",""description"":""An array of PublicAssociationDefinitionConfigurationUpdateRequest objects, each representing a…"",""items"":{""type"":""object"",""properties"":{""category"":{""type"":""string"",""enum"":[""HUBSPOT_DEFINED"",""INTEGRATOR_DEFINED"",""USER_DEFINED"",""WORK""],""description"":""A string representing the category of the association.""},""maxToObjectIds"":{""type"":""integer"",""format"":""int32"",""description"":""An integer specifying the maximum number of object IDs that can be associated.""},""typeId"":{""type"":""integer"",""format"":""int32"",""description"":""An integer that uniquely identifies the type of the association.""}},""required"":[""category"",""maxToObjectIds"",""typeId""]}}},""required"":[""inputs""]}},""description"":""Replace {fromObjectType}, {toObjectType} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""report_high_association_usage"",""endpoint"":""/crm/associations/2026-09/usage/high-usage-report/{userId}"",""method"":""POST"",""outcome"":""Report high association usage. Requests a report of all objects in the portal which have a high usage of associations"",""domain"":""associations"",""requiredParams"":[""userId""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{},""description"":""Replace {userId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_remove_associations"",""endpoint"":""/crm/associations/2026-09/{fromObjectType}/{toObjectType}/batch/archive"",""method"":""POST"",""outcome"":""Batch remove associations. Batch delete associations for objects"",""domain"":""associations"",""requiredParams"":[""fromObjectType"",""toObjectType"",""inputs""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""properties"":{""inputs"":{""type"":""array"",""description"":""An array of PublicAssociationMultiArchive objects, each specifying the associations to be archived."",""items"":{""type"":""object"",""properties"":{""from"":{""type"":""object"",""description"":""Contains the Id of a Public Object""},""to"":{""type"":""array"",""description"":""An array of target objects to which the associations from the source object will be archived."",""items"":{""type"":""object"",""description"":""Contains the Id of a Public Object""}}},""required"":[""from"",""to""]}}},""required"":[""inputs""]}},""description"":""Replace {fromObjectType}, {toObjectType} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_create_default_associations"",""endpoint"":""/crm/associations/2026-09/{fromObjectType}/{toObjectType}/batch/associate/default"",""method"":""POST"",""outcome"":""Batch create default associations. Create the default (most generic) association type between two object types"",""domain"":""associations"",""requiredParams"":[""fromObjectType"",""toObjectType"",""inputs""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""properties"":{""inputs"":{""type"":""array"",""description"":""An array of PublicDefaultAssociationMultiPost objects, each specifying the details of the default…"",""items"":{""type"":""object"",""properties"":{""from"":{""type"":""object"",""description"":""Contains the Id of a Public Object""},""to"":{""type"":""object"",""description"":""Contains the Id of a Public Object""}},""required"":[""from"",""to""]}}},""required"":[""inputs""]}},""description"":""Replace {fromObjectType}, {toObjectType} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_associate_records_labeled"",""endpoint"":""/crm/associations/2026-09/{fromObjectType}/{toObjectType}/batch/create"",""method"":""POST"",""outcome"":""Batch associate records (labeled). Batch create associations for objects"",""domain"":""associations"",""requiredParams"":[""fromObjectType"",""toObjectType"",""inputs""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""properties"":{""inputs"":{""type"":""array"",""description"":""An array of PublicAssociationMultiPost objects, each specifying the details of an association to be…"",""items"":{""type"":""object"",""properties"":{""from"":{""type"":""object"",""description"":""Contains the Id of a Public Object""},""to"":{""type"":""object"",""description"":""Contains the Id of a Public Object""},""types"":{""type"":""array"",""description"":""An array of AssociationSpec objects that define the types of associations to be created between the…"",""items"":{""type"":""object"",""description"":""Defines the type, direction, and details of the relationship between two CRM objects.""}}},""required"":[""from"",""to"",""types""]}}},""required"":[""inputs""]}},""description"":""Replace {fromObjectType}, {toObjectType} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_delete_association_labels"",""endpoint"":""/crm/associations/2026-09/{fromObjectType}/{toObjectType}/batch/labels/archive"",""method"":""POST"",""outcome"":""Batch delete association labels. Batch delete specific association labels for objects."",""domain"":""associations"",""requiredParams"":[""fromObjectType"",""toObjectType"",""inputs""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""properties"":{""inputs"":{""type"":""array"",""description"":""An array of PublicAssociationMultiPost objects, each specifying the details of an association to be…"",""items"":{""type"":""object"",""properties"":{""from"":{""type"":""object"",""description"":""Contains the Id of a Public Object""},""to"":{""type"":""object"",""description"":""Contains the Id of a Public Object""},""types"":{""type"":""array"",""description"":""An array of AssociationSpec objects that define the types of associations to be created between the…"",""items"":{""type"":""object"",""description"":""Defines the type, direction, and details of the relationship between two CRM objects.""}}},""required"":[""from"",""to"",""types""]}}},""required"":[""inputs""]}},""description"":""Replace {fromObjectType}, {toObjectType} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_read_associations"",""endpoint"":""/crm/associations/2026-09/{fromObjectType}/{toObjectType}/batch/read"",""method"":""POST"",""outcome"":""Batch read associations. Batch read associations for objects to specific object type."",""domain"":""associations"",""requiredParams"":[""fromObjectType"",""toObjectType"",""inputs""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""properties"":{""inputs"":{""type"":""array"",""description"":""An array of PublicFetchAssociationsBatchRequest objects, each specifying the details for fetching…"",""items"":{""type"":""object"",""properties"":{""after"":{""type"":""string"",""description"":""A paging cursor token used to retrieve the next set of results in a paginated response.""},""id"":{""type"":""string"",""description"":""The unique identifier for the object whose associations are being fetched.""}},""required"":[""id""]}}},""required"":[""inputs""]}},""description"":""Replace {fromObjectType}, {toObjectType} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""list_association_labels"",""endpoint"":""/crm/associations/2026-09/{fromObjectType}/{toObjectType}/labels"",""method"":""GET"",""outcome"":""List association labels. Returns all association types between two object types"",""domain"":""associations"",""requiredParams"":[""fromObjectType"",""toObjectType""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{},""description"":""Replace {fromObjectType}, {toObjectType} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""create_association_label"",""endpoint"":""/crm/associations/2026-09/{fromObjectType}/{toObjectType}/labels"",""method"":""POST"",""outcome"":""Create association label. Create a user defined association definition"",""domain"":""associations"",""requiredParams"":[""fromObjectType"",""toObjectType"",""label"",""name""],""optionalParams"":[""inverseLabel""],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""properties"":{""inverseLabel"":{""type"":""string"",""description"":""A string representing the inverse label for the association. This property is optional.""},""label"":{""type"":""string"",""description"":""A string representing the label for the association. This is a required property.""},""name"":{""type"":""string"",""description"":""A string representing the name of the association definition. This is a required property.""}},""required"":[""label"",""name""]}},""description"":""Replace {fromObjectType}, {toObjectType} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""update_association_label"",""endpoint"":""/crm/associations/2026-09/{fromObjectType}/{toObjectType}/labels"",""method"":""PUT"",""outcome"":""Update association label. Update a user defined association definition"",""domain"":""associations"",""requiredParams"":[""fromObjectType"",""toObjectType"",""associationTypeId"",""label""],""optionalParams"":[""inverseLabel""],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""properties"":{""associationTypeId"":{""type"":""integer"",""format"":""int32"",""description"":""An integer representing the unique identifier for the association type.""},""inverseLabel"":{""type"":""string"",""description"":""A string representing the inverse label for the association.""},""label"":{""type"":""string"",""description"":""A string representing the label for the association.""}},""required"":[""associationTypeId"",""label""]}},""description"":""Replace {fromObjectType}, {toObjectType} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""delete_association_label"",""endpoint"":""/crm/associations/2026-09/{fromObjectType}/{toObjectType}/labels/{associationTypeId}"",""method"":""DELETE"",""outcome"":""Delete association label. Deletes an association definition"",""domain"":""associations"",""requiredParams"":[""associationTypeId"",""fromObjectType"",""toObjectType""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{},""description"":""Replace {fromObjectType}, {toObjectType}, {associationTypeId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""associate_records_default"",""endpoint"":""/crm/objects/2026-09/{fromObjectType}/{fromObjectId}/associations/default/{toObjectType}/{toObjectId}"",""method"":""PUT"",""outcome"":""Associate records (default). Create the default (most generic) association type between two object types"",""domain"":""associations"",""requiredParams"":[""fromObjectId"",""fromObjectType"",""toObjectId"",""toObjectType""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{},""description"":""Replace {fromObjectType}, {fromObjectId}, {toObjectType}, {toObjectId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""list_associations_for_a_record"",""endpoint"":""/crm/objects/2026-09/{objectType}/{objectId}/associations/{toObjectType}"",""method"":""GET"",""outcome"":""List associations for a record. Retrieve all associations between a specific record and an object type."",""domain"":""associations"",""requiredParams"":[""objectId"",""objectType"",""toObjectType""],""optionalParams"":[""after"",""limit""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""after"":{""type"":""string"",""description"":""The paging cursor token of the last successfully read resource will be returned as the…""},""limit"":{""type"":""integer"",""description"":""The maximum number of results to display per page.""}}}},""description"":""Replace {objectType}, {objectId}, {toObjectType} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""associate_records_labeled"",""endpoint"":""/crm/objects/2026-09/{objectType}/{objectId}/associations/{toObjectType}/{toObjectId}"",""method"":""PUT"",""outcome"":""Associate records (labeled). Set association labels between two records."",""domain"":""associations"",""requiredParams"":[""objectId"",""objectType"",""toObjectId"",""toObjectType""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""array"",""items"":{""type"":""object"",""description"":""Defines the type, direction, and details of the relationship between two CRM objects."",""properties"":{""associationCategory"":{""type"":""string"",""enum"":[""HUBSPOT_DEFINED"",""INTEGRATOR_DEFINED"",""USER_DEFINED"",""WORK""],""description"":""The category of the association, such as \""HUBSPOT_DEFINED\"".""},""associationTypeId"":{""type"":""integer"",""format"":""int32"",""description"":""The ID representing the specific type of association.""}},""required"":[""associationCategory"",""associationTypeId""]}}},""description"":""Replace {objectType}, {objectId}, {toObjectType}, {toObjectId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""remove_associations_between_two_records"",""endpoint"":""/crm/objects/2026-09/{objectType}/{objectId}/associations/{toObjectType}/{toObjectId}"",""method"":""DELETE"",""outcome"":""Remove associations between two records. deletes all associations between two records."",""domain"":""associations"",""requiredParams"":[""objectId"",""objectType"",""toObjectId"",""toObjectType""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{},""description"":""Replace {objectType}, {objectId}, {toObjectType}, {toObjectId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""get_lists_by_id"",""endpoint"":""/crm/lists/2026-09"",""method"":""GET"",""outcome"":""Get lists by ID. Retrieve a list of CRM lists in your HubSpot account."",""domain"":""lists"",""requiredParams"":[],""optionalParams"":[""includeFilters"",""listIds""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""includeFilters"":{""type"":""boolean"",""description"":""A boolean indicating whether to include filters applied to the lists in the response.""},""listIds"":{""type"":""array"",""items"":{""type"":""string""},""description"":""An array of list IDs to filter the lists returned. Each ID should be a string.""}}}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""create_list"",""endpoint"":""/crm/lists/2026-09"",""method"":""POST"",""outcome"":""Create list. Create a new list in your HubSpot account using the specified parameters."",""domain"":""lists"",""requiredParams"":[""name"",""objectTypeId"",""processingType""],""optionalParams"":[""customProperties"",""filterBranch"",""listFolderId"",""listPermissions"",""membershipSettings""],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""properties"":{""customProperties"":{""type"":""object"",""description"":""An object containing custom properties for the list.""},""filterBranch"":{""type"":""object"",""description"":""An object that defines the filter criteria for the list.""},""listFolderId"":{""type"":""integer"",""format"":""int32"",""description"":""A string representing the ID of the folder where the list will be stored.""},""listPermissions"":{""type"":""object"",""properties"":{""teamsWithEditAccess"":{""type"":""array"",""description"":""An array of integers representing the IDs of teams that have edit access to the list."",""items"":{""type"":""integer"",""format"":""int32""}},""usersWithEditAccess"":{""type"":""array"",""description"":""An array of integers representing the IDs of users that have edit access to the list."",""items"":{""type"":""integer"",""format"":""int32""}}},""required"":[""teamsWithEditAccess"",""usersWithEditAccess""]},""membershipSettings"":{""type"":""object"",""properties"":{""includeUnassigned"":{""type"":""boolean"",""description"":""A boolean indicating whether to include unassigned records in the membership settings.""},""membershipTeamId"":{""type"":""integer"",""format"":""int32"",""description"":""A string representing the unique identifier of the team associated with the membership settings.""}}},""name"":{""type"":""string"",""description"":""A string representing the name of the list. This is used to identify the list within the system.""},""objectTypeId"":{""type"":""string"",""description"":""A string indicating the type of objects that the list will contain.""},""processingType"":{""type"":""string"",""description"":""A string that specifies the processing type of the list.""}},""required"":[""name"",""objectTypeId"",""processingType""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""list_folders"",""endpoint"":""/crm/lists/2026-09/folders"",""method"":""GET"",""outcome"":""List folders. Retrieve a list of folders within the CRM lists."",""domain"":""lists"",""requiredParams"":[],""optionalParams"":[""folderId""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""folderId"":{""type"":""string"",""description"":""The unique identifier of the folder to retrieve. Defaults to '0' if not specified.""}}}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""create_folder"",""endpoint"":""/crm/lists/2026-09/folders"",""method"":""POST"",""outcome"":""Create folder. Create a new folder within the CRM lists in your HubSpot account."",""domain"":""lists"",""requiredParams"":[""name""],""optionalParams"":[""parentFolderId""],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""properties"":{""name"":{""type"":""string"",""description"":""A string representing the name of the folder to be created.""},""parentFolderId"":{""type"":""string"",""description"":""A string representing the unique identifier of the parent folder under which the new folder will be…""}},""required"":[""name""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""move_list_to_folder"",""endpoint"":""/crm/lists/2026-09/folders/move-list"",""method"":""PUT"",""outcome"":""Move list to folder. Move a list to a different folder within your HubSpot account."",""domain"":""lists"",""requiredParams"":[""listId"",""newFolderId""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""properties"":{""listId"":{""type"":""string"",""description"":""The unique identifier of the list to be moved. It is a string.""},""newFolderId"":{""type"":""string"",""description"":""The unique identifier of the folder where the list will be moved to. It is a string.""}},""required"":[""listId"",""newFolderId""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""delete_folder"",""endpoint"":""/crm/lists/2026-09/folders/{folderId}"",""method"":""DELETE"",""outcome"":""Delete folder. Delete a specific folder within the CRM lists by providing the folder's unique identifier."",""domain"":""lists"",""requiredParams"":[""folderId""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{},""description"":""Replace {folderId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""move_folder"",""endpoint"":""/crm/lists/2026-09/folders/{folderId}/move/{newParentFolderId}"",""method"":""PUT"",""outcome"":""Move folder. Move a folder to a new parent folder within the CRM lists."",""domain"":""lists"",""requiredParams"":[""folderId"",""newParentFolderId""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{},""description"":""Replace {folderId}, {newParentFolderId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""rename_folder"",""endpoint"":""/crm/lists/2026-09/folders/{folderId}/rename"",""method"":""PUT"",""outcome"":""Rename folder. Rename an existing folder in the CRM lists by specifying the folder's ID and the new…"",""domain"":""lists"",""requiredParams"":[""folderId""],""optionalParams"":[""newFolderName""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""newFolderName"":{""type"":""string"",""description"":""The new name for the folder. It should be a string representing the desired folder name.""}}}},""description"":""Replace {folderId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""get_legacy_list_id_mapping"",""endpoint"":""/crm/lists/2026-09/idmapping"",""method"":""GET"",""outcome"":""Get legacy list ID mapping. Retrieve the mapping of legacy list IDs to their current IDs in the HubSpot system."",""domain"":""lists"",""requiredParams"":[],""optionalParams"":[""legacyListId""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""legacyListId"":{""type"":""string"",""description"":""The legacy list ID for which you want to retrieve the current ID mapping.""}}}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""map_legacy_list_ids"",""endpoint"":""/crm/lists/2026-09/idmapping"",""method"":""POST"",""outcome"":""Map legacy list IDs. Map legacy list IDs to their corresponding new IDs in the HubSpot system."",""domain"":""lists"",""requiredParams"":[],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""array"",""items"":{""type"":""string""}}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""get_list_by_name"",""endpoint"":""/crm/lists/2026-09/object-type-id/{objectTypeId}/name/{listName}"",""method"":""GET"",""outcome"":""Get list by name. Retrieve a specific list by its name and object type ID in your HubSpot account."",""domain"":""lists"",""requiredParams"":[""listName"",""objectTypeId""],""optionalParams"":[""includeFilters""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""includeFilters"":{""type"":""boolean"",""description"":""A boolean indicating whether to include filters in the response. Defaults to false.""}}}},""description"":""Replace {objectTypeId}, {listName} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_read_list_memberships"",""endpoint"":""/crm/lists/2026-09/records/memberships/batch/read"",""method"":""POST"",""outcome"":""Batch read list memberships. Retrieve batch membership information for records within specified lists."",""domain"":""lists"",""requiredParams"":[""inputs""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""properties"":{""inputs"":{""type"":""array"",""description"":""An array of record ID inputs. Each element is a string representing a unique record ID to be…"",""items"":{""type"":""object"",""properties"":{""objectTypeId"":{""type"":""string"",""description"":""A string representing the unique identifier of the object type associated with the record.""},""recordId"":{""type"":""string"",""description"":""A string representing the unique identifier of the record.""}},""required"":[""objectTypeId"",""recordId""]}}},""required"":[""inputs""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""get_list_memberships_for_a_record"",""endpoint"":""/crm/lists/2026-09/records/{objectTypeId}/{recordId}/memberships"",""method"":""GET"",""outcome"":""Get list memberships for a record. Retrieve the list memberships for a specific record within a specified object type."",""domain"":""lists"",""requiredParams"":[""objectTypeId"",""recordId""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{},""description"":""Replace {objectTypeId}, {recordId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""search_lists"",""endpoint"":""/crm/lists/2026-09/search"",""method"":""POST"",""outcome"":""Search lists. Search for lists within your HubSpot account using various criteria."",""domain"":""lists"",""requiredParams"":[""additionalProperties"",""listIds"",""offset"",""processingTypes""],""optionalParams"":[""count"",""objectTypeId"",""query"",""sort""],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""properties"":{""additionalProperties"":{""type"":""array"",""description"":""An array of strings representing additional properties to include in the search."",""items"":{""type"":""string""}},""count"":{""type"":""integer"",""format"":""int32"",""description"":""An integer specifying the number of results to return.""},""listIds"":{""type"":""array"",""description"":""An array of strings specifying the IDs of the lists to search."",""items"":{""type"":""string""}},""objectTypeId"":{""type"":""string"",""description"":""A string representing the object type ID to filter the lists.""},""offset"":{""type"":""integer"",""format"":""int32"",""description"":""An integer used for pagination, indicating the starting point for the search results.""},""processingTypes"":{""type"":""array"",""description"":""An array of strings indicating the types of processing to apply to the search results."",""items"":{""type"":""string""}},""query"":{""type"":""string"",""description"":""A string representing the search query to filter the lists.""},""sort"":{""type"":""string"",""description"":""A string specifying the sorting criteria for the search results.""}},""required"":[""additionalProperties"",""listIds"",""offset"",""processingTypes""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""get_list"",""endpoint"":""/crm/lists/2026-09/{listId}"",""method"":""GET"",""outcome"":""Get list. Retrieve details of a specific list in your HubSpot account using the list's unique…"",""domain"":""lists"",""requiredParams"":[""listId""],""optionalParams"":[""includeFilters""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""includeFilters"":{""type"":""boolean"",""description"":""A boolean indicating whether to include the list's filters in the response. Defaults to false.""}}}},""description"":""Replace {listId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""delete_list"",""endpoint"":""/crm/lists/2026-09/{listId}"",""method"":""DELETE"",""outcome"":""Delete list. Delete a specific list in your HubSpot account using its unique identifier."",""domain"":""lists"",""requiredParams"":[""listId""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{},""description"":""Replace {listId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""list_members_of_a_list"",""endpoint"":""/crm/lists/2026-09/{listId}/memberships"",""method"":""GET"",""outcome"":""List members of a list. Retrieve the memberships of a specific list in your HubSpot account."",""domain"":""lists"",""requiredParams"":[""listId""],""optionalParams"":[""after"",""before"",""limit""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""after"":{""type"":""string"",""description"":""A cursor token for pagination. Use the value from the previous response's paging.next.after field…""},""before"":{""type"":""string"",""description"":""A cursor token for pagination. Use this to retrieve the previous set of results.""},""limit"":{""type"":""integer"",""description"":""The maximum number of results to display per page. Defaults to 100.""}}}},""description"":""Replace {listId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""remove_all_members_from_a_list"",""endpoint"":""/crm/lists/2026-09/{listId}/memberships"",""method"":""DELETE"",""outcome"":""Remove all members from a list. Delete all memberships associated with a specific list in your HubSpot account."",""domain"":""lists"",""requiredParams"":[""listId""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{},""description"":""Replace {listId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""add_records_to_a_list"",""endpoint"":""/crm/lists/2026-09/{listId}/memberships/add"",""method"":""PUT"",""outcome"":""Add records to a list. Add memberships to a specified list in your HubSpot account."",""domain"":""lists"",""requiredParams"":[""listId""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""array"",""items"":{""type"":""string""}}},""description"":""Replace {listId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""add_and_remove_records_in_a_list"",""endpoint"":""/crm/lists/2026-09/{listId}/memberships/add-and-remove"",""method"":""PUT"",""outcome"":""Add and remove records in a list. Update the memberships of a list by adding and removing members in a single operation."",""domain"":""lists"",""requiredParams"":[""listId"",""recordIdsToAdd"",""recordIdsToRemove""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""properties"":{""recordIdsToAdd"":{""type"":""array"",""description"":""An array of strings representing the unique identifiers of records to be added to the list."",""items"":{""type"":""string""}},""recordIdsToRemove"":{""type"":""array"",""description"":""An array of strings representing the unique identifiers of records to be removed from the list."",""items"":{""type"":""string""}}},""required"":[""recordIdsToAdd"",""recordIdsToRemove""]}},""description"":""Replace {listId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""add_records_from_another_list"",""endpoint"":""/crm/lists/2026-09/{listId}/memberships/add-from/{sourceListId}"",""method"":""PUT"",""outcome"":""Add records from another list. Add memberships to a specified list from another source list."",""domain"":""lists"",""requiredParams"":[""listId"",""sourceListId""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{},""description"":""Replace {listId}, {sourceListId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""get_list_membership_join_order"",""endpoint"":""/crm/lists/2026-09/{listId}/memberships/join-order"",""method"":""GET"",""outcome"":""Get list membership join order. Retrieve the join order of memberships for a specific list in your HubSpot account."",""domain"":""lists"",""requiredParams"":[""listId""],""optionalParams"":[""after"",""before"",""limit""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""after"":{""type"":""string"",""description"":""The paging cursor token of the last successfully read resource will be returned as the…""},""before"":{""type"":""string"",""description"":""A cursor token to retrieve results before a specific point in the list.""},""limit"":{""type"":""integer"",""description"":""The maximum number of results to display per page. Defaults to 100.""}}}},""description"":""Replace {listId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""remove_records_from_a_list"",""endpoint"":""/crm/lists/2026-09/{listId}/memberships/remove"",""method"":""PUT"",""outcome"":""Remove records from a list. Remove memberships from a specific list in your HubSpot account."",""domain"":""lists"",""requiredParams"":[""listId""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""array"",""items"":{""type"":""string""}}},""description"":""Replace {listId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""restore_list"",""endpoint"":""/crm/lists/2026-09/{listId}/restore"",""method"":""PUT"",""outcome"":""Restore list. Restore a previously deleted list in your HubSpot account."",""domain"":""lists"",""requiredParams"":[""listId""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{},""description"":""Replace {listId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""get_list_conversion_schedule"",""endpoint"":""/crm/lists/2026-09/{listId}/schedule-conversion"",""method"":""GET"",""outcome"":""Get list conversion schedule. Retrieve the scheduled conversion details for a specific list in your HubSpot account."",""domain"":""lists"",""requiredParams"":[""listId""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{},""description"":""Replace {listId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""schedule_list_conversion"",""endpoint"":""/crm/lists/2026-09/{listId}/schedule-conversion"",""method"":""PUT"",""outcome"":""Schedule list conversion. Schedule a conversion for a specific list in your HubSpot account."",""domain"":""lists"",""requiredParams"":[""listId""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object""}},""description"":""Replace {listId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""delete_list_conversion_schedule"",""endpoint"":""/crm/lists/2026-09/{listId}/schedule-conversion"",""method"":""DELETE"",""outcome"":""Delete list conversion schedule. Delete a scheduled conversion for a specific list in your HubSpot account."",""domain"":""lists"",""requiredParams"":[""listId""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{},""description"":""Replace {listId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""get_list_size_history"",""endpoint"":""/crm/lists/2026-09/{listId}/size-and-edits-history/between"",""method"":""GET"",""outcome"":""Get list size history. Retrieve the size and edits history of a specific list within a defined date range."",""domain"":""lists"",""requiredParams"":[""listId""],""optionalParams"":[""endDate"",""startDate""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""endDate"":{""type"":""string"",""description"":""The end date for the history retrieval, formatted as a date-time string.""},""startDate"":{""type"":""string"",""description"":""The start date for the history retrieval, formatted as a date-time string.""}}}},""description"":""Replace {listId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""update_list_filters"",""endpoint"":""/crm/lists/2026-09/{listId}/update-list-filters"",""method"":""PUT"",""outcome"":""Update list filters. Update the filters for a specific list in your HubSpot account."",""domain"":""lists"",""requiredParams"":[""listId"",""filterBranch""],""optionalParams"":[""enrollObjectsInWorkflows""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""enrollObjectsInWorkflows"":{""type"":""boolean"",""description"":""A boolean indicating whether to enroll objects in workflows based on the updated filters.""}}},""body"":{""type"":""object"",""properties"":{""filterBranch"":{""type"":""object"",""description"":""A complex object that defines the structure and logic of the filters to be applied to the list.""}},""required"":[""filterBranch""]}},""description"":""Replace {listId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""update_list_name"",""endpoint"":""/crm/lists/2026-09/{listId}/update-list-name"",""method"":""PUT"",""outcome"":""Update list name. Update the name of a specific list in your HubSpot account."",""domain"":""lists"",""requiredParams"":[""listId""],""optionalParams"":[""includeFilters"",""listName""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""includeFilters"":{""type"":""boolean"",""description"":""A boolean indicating whether to include filters in the response. Defaults to false.""},""listName"":{""type"":""string"",""description"":""The new name for the list. It should be a string representing the desired name.""}}}},""description"":""Replace {listId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""list_imports"",""endpoint"":""/crm/imports/2026-09"",""method"":""GET"",""outcome"":""List imports. Retrieve a list of imports in your HubSpot account."",""domain"":""imports"",""requiredParams"":[],""optionalParams"":[""after"",""limit""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""after"":{""type"":""string"",""description"":""The paging cursor token of the last successfully read resource will be returned as the…""},""limit"":{""type"":""integer"",""description"":""The maximum number of results to display per page.""}}}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""create_import"",""endpoint"":""/crm/imports/2026-09"",""method"":""POST"",""outcome"":""Create import. Create a new import in your HubSpot account by uploading files and specifying import…"",""domain"":""imports"",""requiredParams"":[],""optionalParams"":[""files"",""importRequest""],""schema"":{""type"":""object"",""properties"":{""form_data"":{""type"":""object"",""properties"":{""files"":{""type"":""string""},""importRequest"":{""type"":""string""}}}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""get_import"",""endpoint"":""/crm/imports/2026-09/{importId}"",""method"":""GET"",""outcome"":""Get import. A complete summary of an import record, including any updates."",""domain"":""imports"",""requiredParams"":[""importId""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{},""description"":""Replace {importId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""cancel_import"",""endpoint"":""/crm/imports/2026-09/{importId}/cancel"",""method"":""POST"",""outcome"":""Cancel import. This allows a developer to cancel an active import."",""domain"":""imports"",""requiredParams"":[""importId""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{},""description"":""Replace {importId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""get_import_errors"",""endpoint"":""/crm/imports/2026-09/{importId}/errors"",""method"":""GET"",""outcome"":""Get import errors. Retrieves detailed error records for a specific import operation, enabling you to…"",""domain"":""imports"",""requiredParams"":[""importId""],""optionalParams"":[""after"",""includeErrorMessage"",""includeRowData"",""limit""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""after"":{""type"":""string"",""description"":""The paging cursor token of the last successfully read resource will be returned as the…""},""includeErrorMessage"":{""type"":""boolean"",""description"":""A boolean indicating whether to include detailed error messages in the response.""},""includeRowData"":{""type"":""boolean"",""description"":""A boolean indicating whether to include the row data associated with each error in the response.""},""limit"":{""type"":""integer"",""description"":""The maximum number of results to display per page.""}}}},""description"":""Replace {importId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""start_export"",""endpoint"":""/crm/exports/2026-09/export/async"",""method"":""POST"",""outcome"":""Start export. Begins exporting CRM data for the portal as specified in the request body"",""domain"":""exports"",""requiredParams"":[],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object""}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""get_export_task_status"",""endpoint"":""/crm/exports/2026-09/export/async/tasks/{taskId}/status"",""method"":""GET"",""outcome"":""Get export task status. Returns the status of the export with taskId, including the URL of the resulting file if…"",""domain"":""exports"",""requiredParams"":[""taskId""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{},""description"":""Replace {taskId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""get_export"",""endpoint"":""/crm/exports/2026-09/export/{exportId}"",""method"":""GET"",""outcome"":""Get export. Retrieve detailed information about a specific CRM export, including its current state…"",""domain"":""exports"",""requiredParams"":[""exportId""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{},""description"":""Replace {exportId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""list_owners"",""endpoint"":""/crm/owners/2026-09"",""method"":""GET"",""outcome"":""List owners. Retrieve a paginated list of owners from your HubSpot account."",""domain"":""owners"",""requiredParams"":[],""optionalParams"":[""after"",""archived"",""email"",""limit""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""after"":{""type"":""string"",""description"":""The paging cursor token of the last successfully read resource will be returned as the…""},""archived"":{""type"":""boolean"",""description"":""Whether to return only results that have been archived.""},""email"":{""type"":""string"",""description"":""Filter by email address (optional)""},""limit"":{""type"":""integer"",""description"":""The maximum number of results to display per page.""}}}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""get_owner"",""endpoint"":""/crm/owners/2026-09/{ownerId}"",""method"":""GET"",""outcome"":""Get owner. Retrieve details of a specific owner using either their 'id' or 'userId'."",""domain"":""owners"",""requiredParams"":[""ownerId""],""optionalParams"":[""archived"",""idProperty""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""archived"":{""type"":""boolean"",""description"":""Whether to return only results that have been archived.""},""idProperty"":{""type"":""string"",""description"":""Specifies which property to use for identifying the owner. Valid values are 'id' or 'userId'."",""enum"":[""id"",""userId""]}}}},""description"":""Replace {ownerId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""list_pipelines"",""endpoint"":""/crm/pipelines/2026-09/{objectType}"",""method"":""GET"",""outcome"":""List pipelines. Retrieve all pipelines for a specified object type in your HubSpot account."",""domain"":""pipelines"",""requiredParams"":[""objectType""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{},""description"":""Replace {objectType} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""create_pipeline"",""endpoint"":""/crm/pipelines/2026-09/{objectType}"",""method"":""POST"",""outcome"":""Create pipeline. Create a new pipeline for a specified object type in your HubSpot account."",""domain"":""pipelines"",""requiredParams"":[""objectType"",""displayOrder"",""label"",""stages""],""optionalParams"":[""pipelineId""],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""properties"":{""displayOrder"":{""type"":""integer"",""format"":""int32"",""description"":""An integer indicating the order in which the pipeline appears relative to other pipelines.""},""label"":{""type"":""string"",""description"":""A string representing the name or title of the pipeline.""},""pipelineId"":{""type"":""string"",""description"":""A string that uniquely identifies the pipeline.""},""stages"":{""type"":""array"",""description"":""An array of PipelineStageInput objects, each representing a stage within the pipeline."",""items"":{""type"":""object"",""properties"":{""displayOrder"":{""type"":""integer"",""format"":""int32"",""description"":""An integer indicating the position of this stage within the pipeline.""},""label"":{""type"":""string"",""description"":""The name of the pipeline stage. It is a string that provides a human-readable identifier for the…""},""metadata"":{""type"":""object"",""description"":""An object containing additional properties for the stage.""},""stageId"":{""type"":""string"",""description"":""A string that uniquely identifies the stage within the pipeline.""}},""required"":[""displayOrder"",""label"",""metadata""]}}},""required"":[""displayOrder"",""label"",""stages""]}},""description"":""Replace {objectType} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""get_pipeline"",""endpoint"":""/crm/pipelines/2026-09/{objectType}/{pipelineId}"",""method"":""GET"",""outcome"":""Get pipeline. Retrieve detailed information about a specific pipeline in your HubSpot account."",""domain"":""pipelines"",""requiredParams"":[""objectType"",""pipelineId""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{},""description"":""Replace {objectType}, {pipelineId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""replace_pipeline"",""endpoint"":""/crm/pipelines/2026-09/{objectType}/{pipelineId}"",""method"":""PUT"",""outcome"":""Replace pipeline. Update an existing pipeline in your HubSpot account by specifying the pipeline ID and…"",""domain"":""pipelines"",""requiredParams"":[""objectType"",""pipelineId"",""displayOrder"",""label"",""stages""],""optionalParams"":[""validateDealStageUsagesBeforeDelete"",""validateReferencesBeforeDelete""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""validateDealStageUsagesBeforeDelete"":{""type"":""boolean"",""description"":""A boolean indicating whether to validate deal stage usages before deleting. Defaults to true.""},""validateReferencesBeforeDelete"":{""type"":""boolean"",""description"":""A boolean indicating whether to validate references before deleting. Defaults to true.""}}},""body"":{""type"":""object"",""properties"":{""displayOrder"":{""type"":""integer"",""format"":""int32"",""description"":""An integer indicating the order in which the pipeline appears relative to other pipelines.""},""label"":{""type"":""string"",""description"":""A string representing the name of the pipeline.""},""stages"":{""type"":""array"",""description"":""An array of PipelineStageInput objects, each representing a stage within the pipeline."",""items"":{""type"":""object"",""properties"":{""displayOrder"":{""type"":""integer"",""format"":""int32"",""description"":""An integer indicating the position of this stage within the pipeline.""},""label"":{""type"":""string"",""description"":""The name of the pipeline stage. It is a string that provides a human-readable identifier for the…""},""metadata"":{""type"":""object"",""description"":""An object containing additional properties for the stage.""},""stageId"":{""type"":""string"",""description"":""A string that uniquely identifies the stage within the pipeline.""}},""required"":[""displayOrder"",""label"",""metadata""]}}},""required"":[""displayOrder"",""label"",""stages""]}},""description"":""Replace {objectType}, {pipelineId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""update_pipeline"",""endpoint"":""/crm/pipelines/2026-09/{objectType}/{pipelineId}"",""method"":""PATCH"",""outcome"":""Update pipeline. Update an existing pipeline in your HubSpot account."",""domain"":""pipelines"",""requiredParams"":[""objectType"",""pipelineId""],""optionalParams"":[""validateDealStageUsagesBeforeDelete"",""validateReferencesBeforeDelete"",""archived"",""displayOrder"",""label""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""validateDealStageUsagesBeforeDelete"":{""type"":""boolean"",""description"":""A boolean indicating whether to validate deal stage usages before deleting. Defaults to true.""},""validateReferencesBeforeDelete"":{""type"":""boolean"",""description"":""A boolean indicating whether to validate references before deleting. Defaults to true.""}}},""body"":{""type"":""object"",""properties"":{""archived"":{""type"":""boolean"",""description"":""A boolean value that indicates whether the pipeline is archived.""},""displayOrder"":{""type"":""integer"",""format"":""int32"",""description"":""An integer indicating the position of the pipeline in a list, which determines its display order.""},""label"":{""type"":""string"",""description"":""The name of the pipeline, represented as a string.""}}}},""description"":""Replace {objectType}, {pipelineId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""delete_pipeline"",""endpoint"":""/crm/pipelines/2026-09/{objectType}/{pipelineId}"",""method"":""DELETE"",""outcome"":""Delete pipeline. Delete a specific pipeline in your HubSpot account identified by its object type and…"",""domain"":""pipelines"",""requiredParams"":[""objectType"",""pipelineId""],""optionalParams"":[""validateDealStageUsagesBeforeDelete"",""validateReferencesBeforeDelete""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""validateDealStageUsagesBeforeDelete"":{""type"":""boolean"",""description"":""A boolean indicating whether to validate deal stage usages before deleting the pipeline.""},""validateReferencesBeforeDelete"":{""type"":""boolean"",""description"":""A boolean indicating whether to validate references before deleting the pipeline. Defaults to true.""}}}},""description"":""Replace {objectType}, {pipelineId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""get_pipeline_audit_log"",""endpoint"":""/crm/pipelines/2026-09/{objectType}/{pipelineId}/audit"",""method"":""GET"",""outcome"":""Get pipeline audit log. Retrieve audit logs for a specific pipeline in your HubSpot account."",""domain"":""pipelines"",""requiredParams"":[""objectType"",""pipelineId""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{},""description"":""Replace {objectType}, {pipelineId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""list_pipeline_stages"",""endpoint"":""/crm/pipelines/2026-09/{objectType}/{pipelineId}/stages"",""method"":""GET"",""outcome"":""List pipeline stages. Retrieve all stages for a specific pipeline within a given object type in your HubSpot…"",""domain"":""pipelines"",""requiredParams"":[""objectType"",""pipelineId""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{},""description"":""Replace {objectType}, {pipelineId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""create_pipeline_stage"",""endpoint"":""/crm/pipelines/2026-09/{objectType}/{pipelineId}/stages"",""method"":""POST"",""outcome"":""Create pipeline stage. Create a new stage within a specified pipeline for a given object type in HubSpot."",""domain"":""pipelines"",""requiredParams"":[""objectType"",""pipelineId"",""displayOrder"",""label"",""metadata""],""optionalParams"":[""stageId""],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""properties"":{""displayOrder"":{""type"":""integer"",""format"":""int32"",""description"":""An integer indicating the position of this stage within the pipeline.""},""label"":{""type"":""string"",""description"":""The name of the pipeline stage. It is a string that provides a human-readable identifier for the…""},""metadata"":{""type"":""object"",""description"":""An object containing additional properties for the stage.""},""stageId"":{""type"":""string"",""description"":""A string that uniquely identifies the stage within the pipeline.""}},""required"":[""displayOrder"",""label"",""metadata""]}},""description"":""Replace {objectType}, {pipelineId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""get_pipeline_stage"",""endpoint"":""/crm/pipelines/2026-09/{objectType}/{pipelineId}/stages/{stageId}"",""method"":""GET"",""outcome"":""Get pipeline stage. Retrieve details of a specific stage within a pipeline for a given object type in HubSpot."",""domain"":""pipelines"",""requiredParams"":[""objectType"",""pipelineId"",""stageId""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{},""description"":""Replace {objectType}, {pipelineId}, {stageId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""replace_pipeline_stage"",""endpoint"":""/crm/pipelines/2026-09/{objectType}/{pipelineId}/stages/{stageId}"",""method"":""PUT"",""outcome"":""Replace pipeline stage. Update a specific stage within a pipeline for a given object type in HubSpot."",""domain"":""pipelines"",""requiredParams"":[""objectType"",""pipelineId"",""stageId"",""displayOrder"",""label"",""metadata""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""properties"":{""displayOrder"":{""type"":""integer"",""format"":""int32"",""description"":""An integer indicating the position of the stage within the pipeline.""},""label"":{""type"":""string"",""description"":""The name of the pipeline stage, represented as a string.""},""metadata"":{""type"":""object"",""description"":""An object containing additional properties related to the stage, where each property is a string.""}},""required"":[""displayOrder"",""label"",""metadata""]}},""description"":""Replace {objectType}, {pipelineId}, {stageId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""update_pipeline_stage"",""endpoint"":""/crm/pipelines/2026-09/{objectType}/{pipelineId}/stages/{stageId}"",""method"":""PATCH"",""outcome"":""Update pipeline stage. Update a specific stage within a pipeline in your HubSpot account."",""domain"":""pipelines"",""requiredParams"":[""objectType"",""pipelineId"",""stageId"",""metadata""],""optionalParams"":[""archived"",""displayOrder"",""label""],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""properties"":{""archived"":{""type"":""boolean"",""description"":""A boolean indicating whether the pipeline stage is archived.""},""displayOrder"":{""type"":""integer"",""format"":""int32"",""description"":""An integer specifying the order in which the stage appears relative to other stages.""},""label"":{""type"":""string"",""description"":""A string representing the name or title of the pipeline stage.""},""metadata"":{""type"":""object"",""description"":""An object containing additional properties related to the pipeline stage, where each property is a…""}},""required"":[""metadata""]}},""description"":""Replace {objectType}, {pipelineId}, {stageId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""delete_pipeline_stage"",""endpoint"":""/crm/pipelines/2026-09/{objectType}/{pipelineId}/stages/{stageId}"",""method"":""DELETE"",""outcome"":""Delete pipeline stage. Delete a specific stage from a pipeline in your HubSpot account."",""domain"":""pipelines"",""requiredParams"":[""objectType"",""pipelineId"",""stageId""],""optionalParams"":[""validateReferencesBeforeDelete""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""validateReferencesBeforeDelete"":{""type"":""boolean"",""description"":""A boolean flag indicating whether to validate references before deleting the stage.""}}}},""description"":""Replace {objectType}, {pipelineId}, {stageId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""get_pipeline_stage_audit_log"",""endpoint"":""/crm/pipelines/2026-09/{objectType}/{pipelineId}/stages/{stageId}/audit"",""method"":""GET"",""outcome"":""Get pipeline stage audit log. Retrieve the audit information for a specific stage within a pipeline in your HubSpot…"",""domain"":""pipelines"",""requiredParams"":[""objectType"",""pipelineId"",""stageId""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{},""description"":""Replace {objectType}, {pipelineId}, {stageId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""list_properties"",""endpoint"":""/crm/properties/2026-09/{objectType}"",""method"":""GET"",""outcome"":""List properties. Read all existing properties for the specified object type and HubSpot account."",""domain"":""properties"",""requiredParams"":[""objectType""],""optionalParams"":[""archived"",""dataSensitivity"",""locale"",""properties""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""archived"":{""type"":""boolean"",""description"":""Whether to return only results that have been archived.""},""dataSensitivity"":{""type"":""string"",""description"":""Filter properties based on data sensitivity level."",""enum"":[""highly_sensitive"",""non_sensitive"",""sensitive""]},""locale"":{""type"":""string"",""description"":""Specify the locale to retrieve properties in a particular language or regional format.""},""properties"":{""type"":""string"",""description"":""A comma-separated list of property names to include in the response.""}}}},""description"":""Replace {objectType} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""create_property"",""endpoint"":""/crm/properties/2026-09/{objectType}"",""method"":""POST"",""outcome"":""Create property. Create and return a copy of a new property for the specified object type."",""domain"":""properties"",""requiredParams"":[""objectType"",""fieldType"",""groupName"",""label"",""name"",""type""],""optionalParams"":[""calculationFormula"",""currencyPropertyName"",""dataSensitivity"",""description"",""displayOrder"",""externalOptions"",""formField"",""hasUniqueValue"",""hidden"",""numberDisplayHint"",""options"",""referencedObjectType"",""showCurrencySymbol"",""textDisplayHint""],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""properties"":{""calculationFormula"":{""type"":""string"",""description"":""Represents a formula that is used to compute a calculated property.""},""currencyPropertyName"":{""type"":""string"",""description"":""A string representing the name of the currency property.""},""dataSensitivity"":{""type"":""string"",""enum"":[""highly_sensitive"",""non_sensitive"",""sensitive""],""description"":""Indicates the sensitivity level of the property, with options: highly_sensitive, non_sensitive, or…""},""description"":{""type"":""string"",""description"":""A description of the property that will be shown as help text in HubSpot.""},""displayOrder"":{""type"":""integer"",""format"":""int32"",""description"":""Properties are displayed in order starting with the lowest positive integer value.""},""externalOptions"":{""type"":""boolean"",""description"":""Applicable only for 'enumeration' type properties.""},""fieldType"":{""type"":""string"",""enum"":[""booleancheckbox"",""calculation_equation"",""checkbox"",""date"",""file"",""html"",""number"",""phonenumber"",""radio"",""select"",""text"",""textarea""],""description"":""Controls how the property appears in HubSpot.""},""formField"":{""type"":""boolean"",""description"":""Whether or not the property can be used in a HubSpot form.""},""groupName"":{""type"":""string"",""description"":""The name of the property group the property belongs to.""},""hasUniqueValue"":{""type"":""boolean"",""description"":""Whether or not the property's value must be unique. Once set, this can't be changed.""},""hidden"":{""type"":""boolean"",""description"":""If true, the property won't be visible and can't be used in HubSpot.""},""label"":{""type"":""string"",""description"":""A human-readable property label that will be shown in HubSpot.""},""name"":{""type"":""string"",""description"":""The internal property name, which must be used when referencing the property via the API.""},""numberDisplayHint"":{""type"":""string"",""enum"":[""currency"",""duration"",""formatted"",""percentage"",""probability"",""unformatted""],""description"":""A string providing a hint on how to display numbers.""},""options"":{""type"":""array"",""description"":""A list of valid options for the property. This field is required for enumerated properties."",""items"":{""type"":""object"",""properties"":{""description"":{""type"":""string"",""description"":""A description of the option.""},""displayOrder"":{""type"":""integer"",""format"":""int32"",""description"":""Options are shown in order starting with the lowest positive integer value.""},""hidden"":{""type"":""boolean"",""description"":""Hidden options won't be shown in HubSpot.""},""label"":{""type"":""string"",""description"":""A human-readable option label that will be shown in HubSpot.""},""value"":{""type"":""string"",""description"":""The internal value of the option, which must be used when setting the property value through the…""}},""required"":[""displayOrder"",""hidden"",""label"",""value""]}},""referencedObjectType"":{""type"":""string"",""description"":""Should be set to 'OWNER' when 'externalOptions' is true, which causes the property to dynamically…""},""showCurrencySymbol"":{""type"":""boolean"",""description"":""A boolean indicating whether to show the currency symbol for currency fields.""},""textDisplayHint"":{""type"":""string"",""enum"":[""domain_name"",""email"",""ip_address"",""multi_line"",""phone_number"",""physical_address"",""postal_code"",""unformatted_single_line""],""description"":""A string providing a hint on how to display text.""},""type"":{""type"":""string"",""enum"":[""bool"",""date"",""datetime"",""enumeration"",""number"",""phone_number"",""string""],""description"":""The data type of the property.""}},""required"":[""fieldType"",""groupName"",""label"",""name"",""type""]}},""description"":""Replace {objectType} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_archive_properties"",""endpoint"":""/crm/properties/2026-09/{objectType}/batch/archive"",""method"":""POST"",""outcome"":""Batch archive properties. Archive a provided list of properties."",""domain"":""properties"",""requiredParams"":[""objectType"",""inputs""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""properties"":{""inputs"":{""type"":""array"",""description"":""An array of property names to be processed in the batch operation."",""items"":{""type"":""object"",""properties"":{""name"":{""type"":""string"",""description"":""The name of the property to read or modify.""}},""required"":[""name""]}}},""required"":[""inputs""]}},""description"":""Replace {objectType} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_create_properties"",""endpoint"":""/crm/properties/2026-09/{objectType}/batch/create"",""method"":""POST"",""outcome"":""Batch create properties. Create a batch of properties using the same rules as when creating an individual property."",""domain"":""properties"",""requiredParams"":[""objectType"",""inputs""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""properties"":{""inputs"":{""type"":""array"",""description"":""An array of PropertyCreate objects, each representing a property to be created."",""items"":{""type"":""object"",""properties"":{""calculationFormula"":{""type"":""string"",""description"":""Represents a formula that is used to compute a calculated property.""},""currencyPropertyName"":{""type"":""string"",""description"":""A string representing the name of the currency property.""},""dataSensitivity"":{""type"":""string"",""enum"":[""highly_sensitive"",""non_sensitive"",""sensitive""],""description"":""Indicates the sensitivity level of the property, with options: highly_sensitive, non_sensitive, or…""},""description"":{""type"":""string"",""description"":""A description of the property that will be shown as help text in HubSpot.""},""displayOrder"":{""type"":""integer"",""format"":""int32"",""description"":""Properties are displayed in order starting with the lowest positive integer value.""},""externalOptions"":{""type"":""boolean"",""description"":""Applicable only for 'enumeration' type properties.""},""fieldType"":{""type"":""string"",""enum"":[""booleancheckbox"",""calculation_equation"",""checkbox"",""date"",""file"",""html"",""number"",""phonenumber"",""radio"",""select"",""text"",""textarea""],""description"":""Controls how the property appears in HubSpot.""},""formField"":{""type"":""boolean"",""description"":""Whether or not the property can be used in a HubSpot form.""},""groupName"":{""type"":""string"",""description"":""The name of the property group the property belongs to.""},""hasUniqueValue"":{""type"":""boolean"",""description"":""Whether or not the property's value must be unique. Once set, this can't be changed.""},""hidden"":{""type"":""boolean"",""description"":""If true, the property won't be visible and can't be used in HubSpot.""},""label"":{""type"":""string"",""description"":""A human-readable property label that will be shown in HubSpot.""},""name"":{""type"":""string"",""description"":""The internal property name, which must be used when referencing the property via the API.""},""numberDisplayHint"":{""type"":""string"",""enum"":[""currency"",""duration"",""formatted"",""percentage"",""probability"",""unformatted""],""description"":""A string providing a hint on how to display numbers.""},""options"":{""type"":""array"",""description"":""A list of valid options for the property. This field is required for enumerated properties."",""items"":{""type"":""object""}},""referencedObjectType"":{""type"":""string"",""description"":""Should be set to 'OWNER' when 'externalOptions' is true, which causes the property to dynamically…""},""showCurrencySymbol"":{""type"":""boolean"",""description"":""A boolean indicating whether to show the currency symbol for currency fields.""},""textDisplayHint"":{""type"":""string"",""enum"":[""domain_name"",""email"",""ip_address"",""multi_line"",""phone_number"",""physical_address"",""postal_code"",""unformatted_single_line""],""description"":""A string providing a hint on how to display text.""},""type"":{""type"":""string"",""enum"":[""bool"",""date"",""datetime"",""enumeration"",""number"",""phone_number"",""string""],""description"":""The data type of the property.""}},""required"":[""fieldType"",""groupName"",""label"",""name"",""type""]}}},""required"":[""inputs""]}},""description"":""Replace {objectType} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_read_properties"",""endpoint"":""/crm/properties/2026-09/{objectType}/batch/read"",""method"":""POST"",""outcome"":""Batch read properties. Read a provided list of properties."",""domain"":""properties"",""requiredParams"":[""objectType"",""archived"",""dataSensitivity"",""inputs""],""optionalParams"":[""locale""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""locale"":{""type"":""string"",""description"":""A string specifying the locale to use for the response.""}}},""body"":{""type"":""object"",""properties"":{""archived"":{""type"":""boolean"",""description"":""Specifies whether the property is archived.""},""dataSensitivity"":{""type"":""string"",""enum"":[""highly_sensitive"",""non_sensitive"",""sensitive""],""description"":""Indicates the sensitivity level of the data, such as 'non_sensitive', 'sensitive', or…""},""inputs"":{""type"":""array"",""description"":""An array of property names to be included in the batch read operation."",""items"":{""type"":""object"",""properties"":{""name"":{""type"":""string"",""description"":""The name of the property to read or modify.""}},""required"":[""name""]}}},""required"":[""archived"",""dataSensitivity"",""inputs""]}},""description"":""Replace {objectType} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""list_property_groups"",""endpoint"":""/crm/properties/2026-09/{objectType}/groups"",""method"":""GET"",""outcome"":""List property groups. Read all existing property groups for the specified object type and HubSpot account."",""domain"":""properties"",""requiredParams"":[""objectType""],""optionalParams"":[""locale""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""locale"":{""type"":""string"",""description"":""The language locale to use for property group labels.""}}}},""description"":""Replace {objectType} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""create_property_group"",""endpoint"":""/crm/properties/2026-09/{objectType}/groups"",""method"":""POST"",""outcome"":""Create property group. Create and return a copy of a new property group."",""domain"":""properties"",""requiredParams"":[""objectType"",""label"",""name""],""optionalParams"":[""displayOrder""],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""properties"":{""displayOrder"":{""type"":""integer"",""format"":""int32"",""description"":""Property groups are displayed in order starting with the lowest positive integer value.""},""label"":{""type"":""string"",""description"":""A human-readable label that will be shown in HubSpot.""},""name"":{""type"":""string"",""description"":""The internal property group name, which must be used when referencing the property group via the…""}},""required"":[""label"",""name""]}},""description"":""Replace {objectType} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""get_property_group"",""endpoint"":""/crm/properties/2026-09/{objectType}/groups/{groupName}"",""method"":""GET"",""outcome"":""Get property group. Read a property group identified by {groupName}."",""domain"":""properties"",""requiredParams"":[""groupName"",""objectType""],""optionalParams"":[""locale""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""locale"":{""type"":""string"",""description"":""The language locale to use for the response.""}}}},""description"":""Replace {objectType}, {groupName} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""update_property_group"",""endpoint"":""/crm/properties/2026-09/{objectType}/groups/{groupName}"",""method"":""PATCH"",""outcome"":""Update property group. Perform a partial update of a property group identified by {groupName}."",""domain"":""properties"",""requiredParams"":[""groupName"",""objectType""],""optionalParams"":[""displayOrder"",""label""],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""properties"":{""displayOrder"":{""type"":""integer"",""format"":""int32"",""description"":""Property groups are displayed in order starting with the lowest positive integer value.""},""label"":{""type"":""string"",""description"":""A human-readable label that will be shown in HubSpot.""}}}},""description"":""Replace {objectType}, {groupName} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""archive_property_group"",""endpoint"":""/crm/properties/2026-09/{objectType}/groups/{groupName}"",""method"":""DELETE"",""outcome"":""Archive property group. Move a property group identified by {groupName} to the recycling bin."",""domain"":""properties"",""requiredParams"":[""groupName"",""objectType""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{},""description"":""Replace {objectType}, {groupName} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""get_property"",""endpoint"":""/crm/properties/2026-09/{objectType}/{propertyName}"",""method"":""GET"",""outcome"":""Get property. Read a property identified by {propertyName}."",""domain"":""properties"",""requiredParams"":[""objectType"",""propertyName""],""optionalParams"":[""archived"",""dataSensitivity"",""locale"",""properties""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""archived"":{""type"":""boolean"",""description"":""Whether to return only results that have been archived.""},""dataSensitivity"":{""type"":""string"",""description"":""The level of data sensitivity to filter properties by."",""enum"":[""highly_sensitive"",""non_sensitive"",""sensitive""]},""locale"":{""type"":""string"",""description"":""The locale to use for property labels and descriptions.""},""properties"":{""type"":""string"",""description"":""A comma-separated list of property names to include in the response.""}}}},""description"":""Replace {objectType}, {propertyName} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""update_property"",""endpoint"":""/crm/properties/2026-09/{objectType}/{propertyName}"",""method"":""PATCH"",""outcome"":""Update property. Perform a partial update of a property identified by { propertyName }."",""domain"":""properties"",""requiredParams"":[""objectType"",""propertyName""],""optionalParams"":[""calculationFormula"",""currencyPropertyName"",""description"",""displayOrder"",""fieldType"",""formField"",""groupName"",""hidden"",""label"",""numberDisplayHint"",""options"",""showCurrencySymbol"",""textDisplayHint"",""type""],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""properties"":{""calculationFormula"":{""type"":""string"",""description"":""Represents a formula that is used to compute a calculated property.""},""currencyPropertyName"":{""type"":""string"",""description"":""A string specifying the name of the property that holds the currency information, applicable when…""},""description"":{""type"":""string"",""description"":""A description of the property that will be shown as help text in HubSpot.""},""displayOrder"":{""type"":""integer"",""format"":""int32"",""description"":""Properties are displayed in order starting with the lowest positive integer value.""},""fieldType"":{""type"":""string"",""enum"":[""booleancheckbox"",""calculation_equation"",""checkbox"",""date"",""file"",""html"",""number"",""phonenumber"",""radio"",""select"",""text"",""textarea""],""description"":""Controls how the property appears in HubSpot.""},""formField"":{""type"":""boolean"",""description"":""Whether or not the property can be used in a HubSpot form.""},""groupName"":{""type"":""string"",""description"":""The name of the property group the property belongs to.""},""hidden"":{""type"":""boolean"",""description"":""If true, the property won't be visible and can't be used in HubSpot.""},""label"":{""type"":""string"",""description"":""A human-readable property label that will be shown in HubSpot.""},""numberDisplayHint"":{""type"":""string"",""enum"":[""currency"",""duration"",""formatted"",""percentage"",""probability"",""unformatted""],""description"":""A string providing a hint for displaying number values.""},""options"":{""type"":""array"",""description"":""A list of valid options for the property."",""items"":{""type"":""object"",""properties"":{""description"":{""type"":""string"",""description"":""A description of the option.""},""displayOrder"":{""type"":""integer"",""format"":""int32"",""description"":""Options are shown in order starting with the lowest positive integer value.""},""hidden"":{""type"":""boolean"",""description"":""Hidden options won't be shown in HubSpot.""},""label"":{""type"":""string"",""description"":""A human-readable option label that will be shown in HubSpot.""},""value"":{""type"":""string"",""description"":""The internal value of the option, which must be used when setting the property value through the…""}},""required"":[""displayOrder"",""hidden"",""label"",""value""]}},""showCurrencySymbol"":{""type"":""boolean"",""description"":""A boolean indicating whether to display a currency symbol for number fields formatted as currency.""},""textDisplayHint"":{""type"":""string"",""enum"":[""domain_name"",""email"",""ip_address"",""multi_line"",""phone_number"",""physical_address"",""postal_code"",""unformatted_single_line""],""description"":""A string providing a hint for displaying text values.""},""type"":{""type"":""string"",""enum"":[""bool"",""date"",""datetime"",""enumeration"",""number"",""phone_number"",""string""],""description"":""The data type of the property.""}}}},""description"":""Replace {objectType}, {propertyName} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""archive_property"",""endpoint"":""/crm/properties/2026-09/{objectType}/{propertyName}"",""method"":""DELETE"",""outcome"":""Archive property. Move a property identified by {propertyName} to the recycling bin."",""domain"":""properties"",""requiredParams"":[""objectType"",""propertyName""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{},""description"":""Replace {objectType}, {propertyName} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""list_custom_object_schemas"",""endpoint"":""/crm-object-schemas/2026-09/schemas"",""method"":""GET"",""outcome"":""List custom object schemas. Retrieve all custom object schemas, with options to include property definitions…"",""domain"":""schemas"",""requiredParams"":[],""optionalParams"":[""archived"",""includeAssociationDefinitions"",""includeAuditMetadata"",""includePropertyDefinitions""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""archived"":{""type"":""boolean"",""description"":""Whether to return only results that have been archived.""},""includeAssociationDefinitions"":{""type"":""boolean"",""description"":""Whether to include association definitions in the response. Defaults to true.""},""includeAuditMetadata"":{""type"":""boolean"",""description"":""Whether to include audit metadata in the response. Defaults to true.""},""includePropertyDefinitions"":{""type"":""boolean"",""description"":""Whether to include property definitions in the response. Defaults to true.""}}}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""create_custom_object_schema"",""endpoint"":""/crm-object-schemas/2026-09/schemas"",""method"":""POST"",""outcome"":""Create custom object schema. Create a new custom object schema by defining its properties and associations."",""domain"":""schemas"",""requiredParams"":[""allowsSensitiveProperties"",""associatedObjects"",""labels"",""name"",""properties"",""requiredProperties"",""searchableProperties"",""secondaryDisplayProperties"",""shouldCreateSameObjectAssociation""],""optionalParams"":[""description"",""primaryDisplayProperty""],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""properties"":{""allowsSensitiveProperties"":{""type"":""boolean"",""description"":""Determines if the object type can include properties that are marked as sensitive.""},""associatedObjects"":{""type"":""array"",""description"":""Associations defined for this object type."",""items"":{""type"":""string""}},""description"":{""type"":""string"",""description"":""A brief explanation of the object type.""},""labels"":{""type"":""object"",""properties"":{""plural"":{""type"":""string"",""description"":""The word for multiple objects. (There’s no way to change this later.)""},""singular"":{""type"":""string"",""description"":""The word for one object. (There’s no way to change this later.)""}}},""name"":{""type"":""string"",""description"":""A unique name for this object. For internal use only.""},""primaryDisplayProperty"":{""type"":""string"",""description"":""The name of the primary property for this object.""},""properties"":{""type"":""array"",""description"":""Properties defined for this object type."",""items"":{""type"":""object"",""properties"":{""description"":{""type"":""string"",""description"":""A description of the property that will be shown as help text in HubSpot.""},""displayOrder"":{""type"":""integer"",""format"":""int32"",""description"":""The order that this property should be displayed in the HubSpot UI relative to other properties for…""},""externalOptionsReferenceType"":{""type"":""string"",""description"":""Specifies the reference type for external options associated with the property.""},""fieldType"":{""type"":""string"",""description"":""Controls how the property appears in HubSpot.""},""formField"":{""type"":""boolean"",""description"":""Whether the property can be used in a HubSpot form.""},""groupName"":{""type"":""string"",""description"":""The name of the group this property belongs to.""},""hasUniqueValue"":{""type"":""boolean"",""description"":""Whether or not the property's value must be unique. Once set, this can't be changed.""},""hidden"":{""type"":""boolean"",""description"":""Hidden options won't be shown in HubSpot.""},""label"":{""type"":""string"",""description"":""A human-readable property label that will be shown in HubSpot.""},""name"":{""type"":""string"",""description"":""The internal property name, which must be used when referencing the property from the API.""},""numberDisplayHint"":{""type"":""string"",""enum"":[""currency"",""duration"",""formatted"",""percentage"",""probability"",""unformatted""],""description"":""Controls how numeric properties are formatted in the HubSpot UI""},""optionSortStrategy"":{""type"":""string"",""enum"":[""ALPHABETICAL"",""DISPLAY_ORDER""],""description"":""Controls how the property options will be sorted in the HubSpot UI.""},""options"":{""type"":""array"",""description"":""A list of available options for the property. This field is only required for enumerated properties."",""items"":{""type"":""object""}},""referencedObjectType"":{""type"":""string"",""description"":""Defines the options this property will return, e.g. OWNER would return name of users on the portal.""},""searchableInGlobalSearch"":{""type"":""boolean"",""description"":""Allow users to search for information entered to this field (limited to 3 properties)""},""showCurrencySymbol"":{""type"":""boolean"",""description"":""Whether the property will display the currency symbol in the HubSpot UI.""},""textDisplayHint"":{""type"":""string"",""enum"":[""domain_name"",""email"",""ip_address"",""multi_line"",""phone_number"",""physical_address"",""postal_code"",""unformatted_single_line""],""description"":""Controls how text properties are formatted in the HubSpot UI""},""type"":{""type"":""string"",""enum"":[""bool"",""date"",""datetime"",""enumeration"",""number"",""phone_number"",""string""],""description"":""The data type of the property.""}},""required"":[""fieldType"",""label"",""name"",""type""]}},""requiredProperties"":{""type"":""array"",""description"":""The names of properties that should be **required** when creating an object of this type."",""items"":{""type"":""string""}},""searchableProperties"":{""type"":""array"",""description"":""Names of properties that will be indexed for this object type in by HubSpot's product search."",""items"":{""type"":""string""}},""secondaryDisplayProperties"":{""type"":""array"",""description"":""The names of secondary properties for this object."",""items"":{""type"":""string""}},""shouldCreateSameObjectAssociation"":{""type"":""boolean"",""description"":""A boolean indicating whether associations should be created between objects of the same type.""}},""required"":[""allowsSensitiveProperties"",""associatedObjects"",""labels"",""name"",""properties"",""requiredProperties"",""searchableProperties"",""secondaryDisplayProperties"",""shouldCreateSameObjectAssociation""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_read_custom_object_schemas"",""endpoint"":""/crm-object-schemas/2026-09/schemas/batch/read"",""method"":""POST"",""outcome"":""Batch read custom object schemas. Retrieve details of multiple custom object schemas by providing a batch request with…"",""domain"":""schemas"",""requiredParams"":[""includeAssociationDefinitions"",""includeAuditMetadata"",""includePropertyDefinitions"",""inputs""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""properties"":{""includeAssociationDefinitions"":{""type"":""boolean"",""description"":""Indicates whether to include association definitions in the response.""},""includeAuditMetadata"":{""type"":""boolean"",""description"":""Indicates whether to include audit metadata in the response.""},""includePropertyDefinitions"":{""type"":""boolean"",""description"":""Indicates whether to include property definitions in the response.""},""inputs"":{""type"":""array"",""description"":""An array of strings representing the identifiers of the object schemas to be read."",""items"":{""type"":""string""}}},""required"":[""includeAssociationDefinitions"",""includeAuditMetadata"",""includePropertyDefinitions"",""inputs""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""get_custom_object_schema"",""endpoint"":""/crm-object-schemas/2026-09/schemas/{objectType}"",""method"":""GET"",""outcome"":""Get custom object schema. Retrieve details of a custom object schema, including its properties and associations…"",""domain"":""schemas"",""requiredParams"":[""objectType""],""optionalParams"":[""includeAssociationDefinitions"",""includeAuditMetadata"",""includePropertyDefinitions""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""includeAssociationDefinitions"":{""type"":""boolean"",""description"":""A boolean indicating whether to include association definitions in the response. Defaults to true.""},""includeAuditMetadata"":{""type"":""boolean"",""description"":""A boolean indicating whether to include audit metadata in the response. Defaults to true.""},""includePropertyDefinitions"":{""type"":""boolean"",""description"":""A boolean indicating whether to include property definitions in the response. Defaults to true.""}}}},""description"":""Replace {objectType} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""update_custom_object_schema"",""endpoint"":""/crm-object-schemas/2026-09/schemas/{objectType}"",""method"":""PATCH"",""outcome"":""Update custom object schema. Update attributes of a custom object schema, such as properties and labels, using the…"",""domain"":""schemas"",""requiredParams"":[""objectType"",""clearDescription""],""optionalParams"":[""allowsSensitiveProperties"",""description"",""labels"",""primaryDisplayProperty"",""requiredProperties"",""restorable"",""searchableProperties"",""secondaryDisplayProperties""],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""properties"":{""allowsSensitiveProperties"":{""type"":""boolean"",""description"":""Determines if the object type can include properties that are marked as sensitive.""},""clearDescription"":{""type"":""boolean"",""description"":""Indicates whether the description of the object type should be cleared.""},""description"":{""type"":""string"",""description"":""A brief explanation of the object type.""},""labels"":{""type"":""object"",""properties"":{""plural"":{""type"":""string"",""description"":""The word for multiple objects. (There’s no way to change this later.)""},""singular"":{""type"":""string"",""description"":""The word for one object. (There’s no way to change this later.)""}}},""primaryDisplayProperty"":{""type"":""string"",""description"":""The name of the primary property for this object.""},""requiredProperties"":{""type"":""array"",""description"":""The names of properties that should be **required** when creating an object of this type."",""items"":{""type"":""string""}},""restorable"":{""type"":""boolean"",""description"":""Specifies if the object type can be restored after being deleted.""},""searchableProperties"":{""type"":""array"",""description"":""Names of properties that will be indexed for this object type in by HubSpot's product search."",""items"":{""type"":""string""}},""secondaryDisplayProperties"":{""type"":""array"",""description"":""The names of secondary properties for this object."",""items"":{""type"":""string""}}},""required"":[""clearDescription""]}},""description"":""Replace {objectType} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""delete_custom_object_schema"",""endpoint"":""/crm-object-schemas/2026-09/schemas/{objectType}"",""method"":""DELETE"",""outcome"":""Delete custom object schema. Remove a custom object schema from the account using its object type ID or fully…"",""domain"":""schemas"",""requiredParams"":[""objectType""],""optionalParams"":[""archived""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""archived"":{""type"":""boolean"",""description"":""Whether to return only results that have been archived.""}}}},""description"":""Replace {objectType} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""create_custom_object_association"",""endpoint"":""/crm-object-schemas/2026-09/schemas/{objectType}/associations"",""method"":""POST"",""outcome"":""Create custom object association. Create a new association between the specified object type and another object type."",""domain"":""schemas"",""requiredParams"":[""objectType"",""fromObjectTypeId"",""toObjectTypeId""],""optionalParams"":[""name""],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""properties"":{""fromObjectTypeId"":{""type"":""string"",""description"":""ID of the primary object type to link from.""},""name"":{""type"":""string"",""description"":""A unique name for this association.""},""toObjectTypeId"":{""type"":""string"",""description"":""ID of the target object type ID to link to.""}},""required"":[""fromObjectTypeId"",""toObjectTypeId""]}},""description"":""Replace {objectType} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""delete_custom_object_association"",""endpoint"":""/crm-object-schemas/2026-09/schemas/{objectType}/associations/{associationIdentifier}"",""method"":""DELETE"",""outcome"":""Delete custom object association. Remove an association between two object types identified by the association identifier…"",""domain"":""schemas"",""requiredParams"":[""associationIdentifier"",""objectType""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{},""description"":""Replace {objectType}, {associationIdentifier} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""get_sample_card_response"",""endpoint"":""/crm/extensions/cards-dev/2026-09/sample-response"",""method"":""GET"",""outcome"":""Get sample card response. Returns an example card detail response."",""domain"":""cards"",""requiredParams"":[],""optionalParams"":[]},
        {""cid"":""list_cards"",""endpoint"":""/crm/extensions/cards-dev/2026-09/{appId}"",""method"":""GET"",""outcome"":""List cards. Returns a list of cards for a given app."",""domain"":""cards"",""requiredParams"":[""appId"",""hapikey""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""hapikey"":{""type"":""string"",""description"":""HubSpot developer API key. Required by this operation.""}},""required"":[""hapikey""]}},""description"":""Replace {appId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""create_card"",""endpoint"":""/crm/extensions/cards-dev/2026-09/{appId}"",""method"":""POST"",""outcome"":""Create card. Defines a new card that will become active on an account when this app is installed."",""domain"":""cards"",""requiredParams"":[""appId"",""actions"",""display"",""fetch"",""title"",""hapikey""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""hapikey"":{""type"":""string"",""description"":""HubSpot developer API key. Required by this operation.""}},""required"":[""hapikey""]},""body"":{""type"":""object"",""properties"":{""actions"":{""type"":""object"",""properties"":{""baseUrls"":{""type"":""array"",""description"":""A list of URL prefixes that will be accepted for card action URLs."",""items"":{""type"":""string""}}},""required"":[""baseUrls""]},""display"":{""type"":""object"",""properties"":{""properties"":{""type"":""array"",""description"":""Card display properties. These will will be rendered as \""label : value\"" pairs in the card UI."",""items"":{""type"":""object""}}},""required"":[""properties""]},""fetch"":{""type"":""object"",""properties"":{""cardType"":{""type"":""string"",""enum"":[""EXTERNAL"",""SERVERLESS""],""description"":""A deprecated field to determine the type of card returned.""},""objectTypes"":{""type"":""array"",""description"":""An array of CRM object types where this card should be displayed."",""items"":{""type"":""object""}},""serverlessFunction"":{""type"":""string"",""description"":""A deprecated field to specify serverless functionality with the card""},""targetUrl"":{""type"":""string"",""description"":""URL to a service endpoints that will respond with card details.""}},""required"":[""cardType"",""objectTypes"",""targetUrl""]},""title"":{""type"":""string"",""description"":""The top-level title for this card. Displayed to users in the CRM UI.""}},""required"":[""actions"",""display"",""fetch"",""title""]}},""description"":""Replace {appId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""migrate_card_views"",""endpoint"":""/crm/extensions/cards-dev/2026-09/{appId}/views/migrate"",""method"":""POST"",""outcome"":""Migrate card views. Swaps a Legacy CRM Card with an App Card in views."",""domain"":""cards"",""requiredParams"":[""appId"",""allowDuplicateAppCardIds"",""appCardId"",""legacyCrmCardId"",""hapikey""],""optionalParams"":[""helpdeskAppCardId"",""tabAppCardId""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""hapikey"":{""type"":""string"",""description"":""HubSpot developer API key. Required by this operation.""}},""required"":[""hapikey""]},""body"":{""type"":""object"",""properties"":{""allowDuplicateAppCardIds"":{""type"":""boolean"",""description"":""A boolean flag indicating whether duplicate app card IDs are allowed during the migration process.""},""appCardId"":{""type"":""integer"",""format"":""int64"",""description"":""The unique identifier for the new app card to which views will be migrated.""},""helpdeskAppCardId"":{""type"":""integer"",""format"":""int64"",""description"":""The unique identifier for the helpdesk app card, if applicable. This is an integer in int64 format.""},""legacyCrmCardId"":{""type"":""integer"",""format"":""int64"",""description"":""The unique identifier for the legacy CRM card. This is an integer in int64 format.""},""tabAppCardId"":{""type"":""integer"",""format"":""int64""}},""required"":[""allowDuplicateAppCardIds"",""appCardId"",""legacyCrmCardId""]}},""description"":""Replace {appId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""get_card"",""endpoint"":""/crm/extensions/cards-dev/2026-09/{appId}/{cardId}"",""method"":""GET"",""outcome"":""Get card. Returns the definition for a card with the given ID."",""domain"":""cards"",""requiredParams"":[""appId"",""cardId"",""hapikey""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""hapikey"":{""type"":""string"",""description"":""HubSpot developer API key. Required by this operation.""}},""required"":[""hapikey""]}},""description"":""Replace {appId}, {cardId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""update_card"",""endpoint"":""/crm/extensions/cards-dev/2026-09/{appId}/{cardId}"",""method"":""PATCH"",""outcome"":""Update card. Update a card definition with new details."",""domain"":""cards"",""requiredParams"":[""appId"",""cardId"",""hapikey""],""optionalParams"":[""actions"",""display"",""fetch"",""title""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""hapikey"":{""type"":""string"",""description"":""HubSpot developer API key. Required by this operation.""}},""required"":[""hapikey""]},""body"":{""type"":""object"",""properties"":{""actions"":{""type"":""object"",""properties"":{""baseUrls"":{""type"":""array"",""description"":""A list of URL prefixes that will be accepted for card action URLs."",""items"":{""type"":""string""}}},""required"":[""baseUrls""]},""display"":{""type"":""object"",""properties"":{""properties"":{""type"":""array"",""description"":""Card display properties. These will will be rendered as \""label : value\"" pairs in the card UI."",""items"":{""type"":""object""}}},""required"":[""properties""]},""fetch"":{""type"":""object"",""properties"":{""cardType"":{""type"":""string"",""enum"":[""EXTERNAL"",""SERVERLESS""],""description"":""A deprecated field to determine the type of card returned.""},""objectTypes"":{""type"":""array"",""description"":""An array of CRM object types where this card should be displayed."",""items"":{""type"":""object""}},""serverlessFunction"":{""type"":""string"",""description"":""A deprecated field to specify serverless functionality with the card""},""targetUrl"":{""type"":""string"",""description"":""URL to a service endpoint that will respond with details for this card.""}},""required"":[""objectTypes""]},""title"":{""type"":""string"",""description"":""The top-level title for this card. Displayed to users in the CRM UI.""}}}},""description"":""Replace {appId}, {cardId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""delete_card"",""endpoint"":""/crm/extensions/cards-dev/2026-09/{appId}/{cardId}"",""method"":""DELETE"",""outcome"":""Delete card. Permanently deletes a card definition with the given ID."",""domain"":""cards"",""requiredParams"":[""appId"",""cardId"",""hapikey""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""hapikey"":{""type"":""string"",""description"":""HubSpot developer API key. Required by this operation.""}},""required"":[""hapikey""]}},""description"":""Replace {appId}, {cardId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""get_association_label_limits"",""endpoint"":""/crm/limits/2026-09/associations/labels"",""method"":""GET"",""outcome"":""Get association label limits. Returns limits and usage for custom association labels"",""domain"":""limits"",""requiredParams"":[],""optionalParams"":[""fromObjectTypeId"",""toObjectTypeId""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""fromObjectTypeId"":{""type"":""string"",""description"":""The ID of the object type from which the association starts.""},""toObjectTypeId"":{""type"":""string"",""description"":""The ID of the object type to which the association points.""}}}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""get_record_association_limits"",""endpoint"":""/crm/limits/2026-09/associations/records/from"",""method"":""GET"",""outcome"":""Get record association limits. Returns objects with records approaching or at association limits"",""domain"":""limits"",""requiredParams"":[],""optionalParams"":[]},
        {""cid"":""get_record_association_limits_from_an_object"",""endpoint"":""/crm/limits/2026-09/associations/records/{fromObjectTypeId}/to"",""method"":""GET"",""outcome"":""Get record association limits from an object. Returns objects for which the from object has records approaching or at association limits"",""domain"":""limits"",""requiredParams"":[""fromObjectTypeId""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{},""description"":""Replace {fromObjectTypeId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""get_record_association_limits_between_two_objects"",""endpoint"":""/crm/limits/2026-09/associations/records/{fromObjectTypeId}/{toObjectTypeId}"",""method"":""GET"",""outcome"":""Get record association limits between two objects. Returns records approaching or at association limits between two objects"",""domain"":""limits"",""requiredParams"":[""fromObjectTypeId"",""toObjectTypeId""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{},""description"":""Replace {fromObjectTypeId}, {toObjectTypeId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""get_calculated_property_limits"",""endpoint"":""/crm/limits/2026-09/calculated-properties"",""method"":""GET"",""outcome"":""Get calculated property limits. Returns overall limit and per object usage for calculated properties"",""domain"":""limits"",""requiredParams"":[],""optionalParams"":[]},
        {""cid"":""get_custom_object_type_limits"",""endpoint"":""/crm/limits/2026-09/custom-object-types"",""method"":""GET"",""outcome"":""Get custom object type limits. Returns limits and usage for custom object schemas"",""domain"":""limits"",""requiredParams"":[],""optionalParams"":[]},
        {""cid"":""get_custom_property_limits"",""endpoint"":""/crm/limits/2026-09/custom-properties"",""method"":""GET"",""outcome"":""Get custom property limits. Returns limits and usage per object for custom properties"",""domain"":""limits"",""requiredParams"":[],""optionalParams"":[]},
        {""cid"":""get_pipeline_limits"",""endpoint"":""/crm/limits/2026-09/pipelines"",""method"":""GET"",""outcome"":""Get pipeline limits. Returns limits and usage per object for pipelines"",""domain"":""limits"",""requiredParams"":[],""optionalParams"":[]},
        {""cid"":""get_record_limits"",""endpoint"":""/crm/limits/2026-09/records"",""method"":""GET"",""outcome"":""Get record limits. Returns limits and usage per object for records"",""domain"":""limits"",""requiredParams"":[],""optionalParams"":[]},
        {""cid"":""list_object_type_enablement_status"",""endpoint"":""/crm/object-library/2026-09/enablement"",""method"":""GET"",""outcome"":""List object type enablement status. For all object types supporting enablement, returns whether they're enabled or disabled"",""domain"":""object_library"",""requiredParams"":[],""optionalParams"":[]},
        {""cid"":""get_object_type_enablement_status"",""endpoint"":""/crm/object-library/2026-09/enablement/{objectTypeId}"",""method"":""GET"",""outcome"":""Get object type enablement status. Fetch whether object type is enabled"",""domain"":""object_library"",""requiredParams"":[""objectTypeId""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{},""description"":""Replace {objectTypeId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""list_object_tags"",""endpoint"":""/crm/object-tags/2026-09/{objectTypeId}"",""method"":""GET"",""outcome"":""List object tags. Retrieve CRM object tags for a specified object type in your HubSpot account."",""domain"":""object_tags"",""requiredParams"":[""objectTypeId""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{},""description"":""Replace {objectTypeId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""create_object_tag"",""endpoint"":""/crm/object-tags/2026-09/{objectTypeId}"",""method"":""POST"",""outcome"":""Create object tag. Create a new CRM object tag for a specified object type in your HubSpot account."",""domain"":""object_tags"",""requiredParams"":[""objectTypeId"",""color"",""displayOrder"",""filterBranch"",""filterPipelineIds"",""name""],""optionalParams"":[""description""],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""properties"":{""color"":{""type"":""string"",""description"":""The color associated with the CRM object tag. It is a string value.""},""description"":{""type"":""string"",""description"":""A string providing additional information about the CRM object tag.""},""displayOrder"":{""type"":""integer"",""format"":""int32"",""description"":""An integer indicating the order in which the tag should be displayed.""},""filterBranch"":{""type"":""object"",""description"":""Defines the filter criteria for the CRM object tag. It can be one of several filter branch types.""},""filterPipelineIds"":{""type"":""array"",""description"":""An array of strings representing the IDs of the pipelines to which the tag applies."",""items"":{""type"":""string""}},""name"":{""type"":""string"",""description"":""The name of the CRM object tag. It is a string value.""}},""required"":[""color"",""displayOrder"",""filterBranch"",""filterPipelineIds"",""name""]}},""description"":""Replace {objectTypeId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""get_object_tag"",""endpoint"":""/crm/object-tags/2026-09/{objectTypeId}/{tagId}"",""method"":""GET"",""outcome"":""Get object tag. Retrieve a specific CRM object tag using its unique identifiers."",""domain"":""object_tags"",""requiredParams"":[""objectTypeId"",""tagId""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{},""description"":""Replace {objectTypeId}, {tagId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""replace_object_tag"",""endpoint"":""/crm/object-tags/2026-09/{objectTypeId}/{tagId}"",""method"":""PUT"",""outcome"":""Replace object tag. Update an existing CRM object tag in your HubSpot account."",""domain"":""object_tags"",""requiredParams"":[""objectTypeId"",""tagId"",""color"",""filterBranch"",""filterPipelineIds"",""name""],""optionalParams"":[""description""],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""properties"":{""color"":{""type"":""string"",""description"":""A string specifying the color associated with the CRM object tag.""},""description"":{""type"":""string"",""description"":""A string providing a description of the CRM object tag.""},""filterBranch"":{""type"":""object"",""description"":""An object that defines the filter branch for the CRM object tag.""},""filterPipelineIds"":{""type"":""array"",""description"":""An array of strings representing the IDs of the pipelines to which the CRM object tag is applicable."",""items"":{""type"":""string""}},""name"":{""type"":""string"",""description"":""A string representing the name of the CRM object tag.""}},""required"":[""color"",""filterBranch"",""filterPipelineIds"",""name""]}},""description"":""Replace {objectTypeId}, {tagId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""update_object_tag"",""endpoint"":""/crm/object-tags/2026-09/{objectTypeId}/{tagId}"",""method"":""PATCH"",""outcome"":""Update object tag. Update an existing CRM object tag in your HubSpot account."",""domain"":""object_tags"",""requiredParams"":[""objectTypeId"",""tagId"",""filterBranch""],""optionalParams"":[""color"",""description"",""filterPipelineIds"",""name""],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""properties"":{""color"":{""type"":""string"",""description"":""An object representing the new color for the CRM object tag.""},""description"":{""type"":""string"",""description"":""An object representing the new description for the CRM object tag.""},""filterBranch"":{""type"":""object"",""description"":""An object representing the new filter branch for the CRM object tag.""},""filterPipelineIds"":{""type"":""array"",""description"":""An object representing the new set of pipeline IDs associated with the CRM object tag."",""items"":{""type"":""string""}},""name"":{""type"":""string"",""description"":""An object representing the new name for the CRM object tag.""}},""required"":[""filterBranch""]}},""description"":""Replace {objectTypeId}, {tagId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""delete_object_tag"",""endpoint"":""/crm/object-tags/2026-09/{objectTypeId}/{tagId}"",""method"":""DELETE"",""outcome"":""Delete object tag. Delete a specific CRM object tag identified by its object type ID and tag ID."",""domain"":""object_tags"",""requiredParams"":[""objectTypeId"",""tagId""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{},""description"":""Replace {objectTypeId}, {tagId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""get_pipeline_rules"",""endpoint"":""/crm/pipelines-rules/2026-09/{objectTypeId}/{pipelineId}"",""method"":""GET"",""outcome"":""Get pipeline rules. Retrieve the rules associated with a specific pipeline in your HubSpot account."",""domain"":""pipeline_rules"",""requiredParams"":[""objectTypeId"",""pipelineId""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{},""description"":""Replace {objectTypeId}, {pipelineId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""replace_pipeline_rules"",""endpoint"":""/crm/pipelines-rules/2026-09/{objectTypeId}/{pipelineId}"",""method"":""PUT"",""outcome"":""Replace pipeline rules. Update the rules for a specific pipeline in your HubSpot account."",""domain"":""pipeline_rules"",""requiredParams"":[""objectTypeId"",""pipelineId"",""governanceValidationRules""],""optionalParams"":[""approvalStage""],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""properties"":{""approvalStage"":{""type"":""object"",""properties"":{""approvalComment"":{""type"":""string"",""description"":""A string that allows an optional comment to be added to the approval rule.""},""approvalMode"":{""type"":""string"",""enum"":[""ALL"",""ANY""],""description"":""Specifies the mode of approval required. It can be either 'ALL', meaning all specified users must…""},""approverUserIds"":{""type"":""array"",""description"":""An array of user IDs representing the users who are authorized to approve the stage transition."",""items"":{""type"":""string""}},""conditionalApprovalFilterBranch"":{""type"":""object"",""description"":""Defines conditional logic for the approval process using a filter branch.""},""pipelineStageId"":{""type"":""string"",""description"":""The unique identifier for the pipeline stage that the approval rule applies to. It is a string.""}},""required"":[""approvalMode"",""approverUserIds"",""pipelineStageId""]},""governanceValidationRules"":{""type"":""object"",""properties"":{""noBackwardsMovementRule"":{""type"":""object"",""properties"":{""enabledForAllStages"":{""type"":""boolean"",""description"":""A boolean indicating whether the validation rule is enabled for all stages in the pipeline.""},""pipelineStageIds"":{""type"":""array"",""description"":""An array of strings representing the specific pipeline stage IDs for which the validation rule is…"",""items"":{""type"":""string""}}},""required"":[""enabledForAllStages"",""pipelineStageIds""]},""noSkippingStagesRule"":{""type"":""object"",""properties"":{""enabledForAllStages"":{""type"":""boolean"",""description"":""A boolean indicating whether the validation rule is enabled for all stages in the pipeline.""},""pipelineStageIds"":{""type"":""array"",""description"":""An array of strings representing the specific pipeline stage IDs for which the validation rule is…"",""items"":{""type"":""string""}}},""required"":[""enabledForAllStages"",""pipelineStageIds""]},""objectCreationRule"":{""type"":""object"",""properties"":{""pipelineStageIds"":{""type"":""array"",""description"":""An array of strings representing the IDs of pipeline stages where objects can be created."",""items"":{""type"":""string""}}},""required"":[""pipelineStageIds""]}},""required"":[""noBackwardsMovementRule"",""noSkippingStagesRule"",""objectCreationRule""]}},""required"":[""governanceValidationRules""]}},""description"":""Replace {objectTypeId}, {pipelineId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""update_pipeline_rules"",""endpoint"":""/crm/pipelines-rules/2026-09/{objectTypeId}/{pipelineId}"",""method"":""PATCH"",""outcome"":""Update pipeline rules. Update the rules for a specific pipeline within a given object type in HubSpot."",""domain"":""pipeline_rules"",""requiredParams"":[""objectTypeId"",""pipelineId""],""optionalParams"":[""approvalStage"",""noBackwardsMovementRule"",""noSkippingStagesRule"",""objectCreationRule""],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""properties"":{""approvalStage"":{""type"":""object"",""properties"":{""approvalComment"":{""type"":""string"",""description"":""A string that allows an optional comment to be added to the approval rule.""},""approvalMode"":{""type"":""string"",""enum"":[""ALL"",""ANY""],""description"":""Specifies the mode of approval required. It can be either 'ALL', meaning all specified users must…""},""approverUserIds"":{""type"":""array"",""description"":""An array of user IDs representing the users who are authorized to approve the stage transition."",""items"":{""type"":""string""}},""conditionalApprovalFilterBranch"":{""type"":""object"",""description"":""Defines conditional logic for the approval process using a filter branch.""},""pipelineStageId"":{""type"":""string"",""description"":""The unique identifier for the pipeline stage that the approval rule applies to. It is a string.""}},""required"":[""approvalMode"",""approverUserIds"",""pipelineStageId""]},""noBackwardsMovementRule"":{""type"":""object"",""properties"":{""enabledForAllStages"":{""type"":""boolean"",""description"":""A boolean indicating whether the validation rule is enabled for all stages in the pipeline.""},""pipelineStageIds"":{""type"":""array"",""description"":""An array of strings representing the specific pipeline stage IDs for which the validation rule is…"",""items"":{""type"":""string""}}},""required"":[""enabledForAllStages"",""pipelineStageIds""]},""noSkippingStagesRule"":{""type"":""object"",""properties"":{""enabledForAllStages"":{""type"":""boolean"",""description"":""A boolean indicating whether the validation rule is enabled for all stages in the pipeline.""},""pipelineStageIds"":{""type"":""array"",""description"":""An array of strings representing the specific pipeline stage IDs for which the validation rule is…"",""items"":{""type"":""string""}}},""required"":[""enabledForAllStages"",""pipelineStageIds""]},""objectCreationRule"":{""type"":""object"",""properties"":{""pipelineStageIds"":{""type"":""array"",""description"":""An array of strings representing the IDs of pipeline stages where objects can be created."",""items"":{""type"":""string""}}},""required"":[""pipelineStageIds""]}}}},""description"":""Replace {objectTypeId}, {pipelineId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""delete_pipeline_rules"",""endpoint"":""/crm/pipelines-rules/2026-09/{objectTypeId}/{pipelineId}"",""method"":""DELETE"",""outcome"":""Delete pipeline rules. Delete a specific set of pipeline rules associated with a given object type and pipeline…"",""domain"":""pipeline_rules"",""requiredParams"":[""objectTypeId"",""pipelineId""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{},""description"":""Replace {objectTypeId}, {pipelineId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""start_pipeline_approval"",""endpoint"":""/crm/pipelines-rules/2026-09/{objectTypeId}/{pipelineId}/approvals/start"",""method"":""POST"",""outcome"":""Start pipeline approval. Initiate the approval process for a specific pipeline within a given object type."",""domain"":""pipeline_rules"",""requiredParams"":[""objectTypeId"",""pipelineId"",""objectId""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""properties"":{""objectId"":{""type"":""integer"",""format"":""int64"",""description"":""The unique identifier of the object for which the approval request is being created.""}},""required"":[""objectId""]}},""description"":""Replace {objectTypeId}, {pipelineId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""get_pipeline_approval"",""endpoint"":""/crm/pipelines-rules/2026-09/{objectTypeId}/{pipelineId}/approvals/{objectId}"",""method"":""GET"",""outcome"":""Get pipeline approval. Retrieve the approval status of a specific object within a pipeline."",""domain"":""pipeline_rules"",""requiredParams"":[""objectId"",""objectTypeId"",""pipelineId""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{},""description"":""Replace {objectTypeId}, {pipelineId}, {objectId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""get_stage_edit_permissions"",""endpoint"":""/crm/pipelines-rules/2026-09/{objectTypeId}/{pipelineId}/stage-edit-permissions"",""method"":""GET"",""outcome"":""Get stage edit permissions. Retrieve the stage edit permissions for a specific pipeline in your HubSpot account."",""domain"":""pipeline_rules"",""requiredParams"":[""objectTypeId"",""pipelineId""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{},""description"":""Replace {objectTypeId}, {pipelineId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""list_property_validation_rules"",""endpoint"":""/crm/property-validations/2026-09/{objectTypeId}"",""method"":""GET"",""outcome"":""List property validation rules. Read all properties with validation rules for a given object."",""domain"":""property_validations"",""requiredParams"":[""objectTypeId""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{},""description"":""Replace {objectTypeId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""list_validation_rules_for_a_property"",""endpoint"":""/crm/property-validations/2026-09/{objectTypeId}/{propertyName}"",""method"":""GET"",""outcome"":""List validation rules for a property. Read a property's validation rules identified by {propertyName}."",""domain"":""property_validations"",""requiredParams"":[""objectTypeId"",""propertyName""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{},""description"":""Replace {objectTypeId}, {propertyName} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""get_property_validation_rule"",""endpoint"":""/crm/property-validations/2026-09/{objectTypeId}/{propertyName}/rule-type/{ruleType}"",""method"":""GET"",""outcome"":""Get property validation rule. Retrieve a specific validation rule for a property identified by its name and rule type."",""domain"":""property_validations"",""requiredParams"":[""objectTypeId"",""propertyName"",""ruleType""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{},""description"":""Replace {objectTypeId}, {propertyName}, {ruleType} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""update_property_validation_rule"",""endpoint"":""/crm/property-validations/2026-09/{objectTypeId}/{propertyName}/rule-type/{ruleType}"",""method"":""PUT"",""outcome"":""Update property validation rule. Update a specific validation rule for a property identified by its name and rule type."",""domain"":""property_validations"",""requiredParams"":[""objectTypeId"",""propertyName"",""ruleType"",""ruleArguments""],""optionalParams"":[""shouldApplyNormalization""],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""properties"":{""ruleArguments"":{""type"":""array"",""description"":""A list of arguments that define the constraints for the validation rule."",""items"":{""type"":""string""}},""shouldApplyNormalization"":{""type"":""boolean"",""description"":""A boolean indicating whether normalization should be applied to the property value as part of the…""}},""required"":[""ruleArguments""]}},""description"":""Replace {objectTypeId}, {propertyName}, {ruleType} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""create_recurring_task"",""endpoint"":""/crm/task-series/2026-09"",""method"":""POST"",""outcome"":""Create recurring task. Create a new task series in the HubSpot CRM."",""domain"":""task_series"",""requiredParams"":[""properties"",""series"",""taskId""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""properties"":{""properties"":{""type"":""object"",""description"":""A map of additional property names to their values, represented as a string-to-string object.""},""series"":{""type"":""object"",""properties"":{""repeatInterval"":{""type"":""string"",""description"":""The recurrence schedule as a standards-compliant RFC-5545 RRULE string.""},""repeatStatus"":{""type"":""string"",""description"":""A string representing the current status of the task series repetition.""},""startsAt"":{""type"":""string"",""format"":""date-time"",""description"":""The date and time when the task series is scheduled to start, in ISO 8601 format.""}}},""taskId"":{""type"":""integer"",""format"":""int64"",""description"":""The unique identifier for the task, represented as an integer in int64 format.""}},""required"":[""properties"",""series"",""taskId""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""get_recurring_task"",""endpoint"":""/crm/task-series/2026-09/{taskId}"",""method"":""GET"",""outcome"":""Get recurring task. Retrieve details of a specific task series using its unique identifier."",""domain"":""task_series"",""requiredParams"":[""taskId""],""optionalParams"":[""properties""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""properties"":{""type"":""array"",""items"":{""type"":""string""},""description"":""A comma-separated list of property names to include in the response.""}}}},""description"":""Replace {taskId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""update_recurring_task"",""endpoint"":""/crm/task-series/2026-09/{taskId}"",""method"":""PATCH"",""outcome"":""Update recurring task. Update the details of a specific task series in your HubSpot account."",""domain"":""task_series"",""requiredParams"":[""taskId""],""optionalParams"":[""properties"",""series""],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""properties"":{""properties"":{""type"":""object"",""description"":""A map of additional property names to their values, represented as key-value pairs where both keys…""},""series"":{""type"":""object"",""properties"":{""repeatInterval"":{""type"":""string"",""description"":""The recurrence schedule as a standards-compliant RFC-5545 RRULE string.""},""repeatStatus"":{""type"":""string"",""description"":""A string representing the current status of the task series repetition.""},""startsAt"":{""type"":""string"",""format"":""date-time"",""description"":""The date and time when the task series is scheduled to start, in ISO 8601 format.""}}}}}},""description"":""Replace {taskId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""stop_recurring_task"",""endpoint"":""/crm/task-series/2026-09/{taskId}"",""method"":""DELETE"",""outcome"":""Stop recurring task. Delete a specific task series in your HubSpot account using its unique identifier."",""domain"":""task_series"",""requiredParams"":[""taskId""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{},""description"":""Replace {taskId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_read_deal_splits"",""endpoint"":""/deal-splits/2026-09/batch/read"",""method"":""POST"",""outcome"":""Batch read deal splits. Read a batch of deal split objects by their associated deal object internal ID"",""domain"":""deal_splits"",""requiredParams"":[""inputs""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""properties"":{""inputs"":{""type"":""array"",""description"":""An array of deal split inputs"",""items"":{""type"":""object"",""description"":""Contains the Id of a Public Object"",""properties"":{""id"":{""type"":""string"",""description"":""The unique identifier for the public object.""}},""required"":[""id""]}}},""required"":[""inputs""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""batch_upsert_deal_splits"",""endpoint"":""/deal-splits/2026-09/batch/upsert"",""method"":""POST"",""outcome"":""Batch upsert deal splits. Create or replace deal splits for deals with the provided IDs."",""domain"":""deal_splits"",""requiredParams"":[""inputs""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""properties"":{""inputs"":{""type"":""array"",""description"":""An array of deal split inputs"",""items"":{""type"":""object"",""properties"":{""id"":{""type"":""integer"",""format"":""int64"",""description"":""The unique identifier for the deal.""},""splits"":{""type"":""array"",""description"":""An array of deal split inputs, each containing an owner ID and a percentage of the deal split."",""items"":{""type"":""object""}}},""required"":[""id"",""splits""]}}},""required"":[""inputs""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""list_forecast_types"",""endpoint"":""/forecast-settings/2026-09/forecast-types"",""method"":""GET"",""outcome"":""List forecast types. Returns all forecast types configured for the portal."",""domain"":""forecast_types"",""requiredParams"":[],""optionalParams"":[]},
        {""cid"":""get_forecast_type"",""endpoint"":""/forecast-settings/2026-09/forecast-types/{forecastTypeId}"",""method"":""GET"",""outcome"":""Get forecast type. Retrieve a specific forecast type by its ID from the HubSpot account."",""domain"":""forecast_types"",""requiredParams"":[""forecastTypeId""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{},""description"":""Replace {forecastTypeId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""transcribe_inbound_call"",""endpoint"":""/crm/extensions/calling/2026-09/inbound-call"",""method"":""POST"",""outcome"":""Transcribe inbound call. This endpoint allows you to submit information about an inbound call to the CRM system."",""domain"":""calling"",""requiredParams"":[""createEngagement"",""engagementProperties"",""externalCallId"",""finalCallStatus"",""fromNumber"",""potentialRecipientUserIds"",""toNumber""],""optionalParams"":[""callStartedTimestamp"",""durationSeconds"",""userId""],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""properties"":{""callStartedTimestamp"":{""type"":""string"",""format"":""date-time"",""description"":""The timestamp indicating when the call started, formatted as a date-time string.""},""createEngagement"":{""type"":""boolean"",""description"":""Indicates whether an engagement should be created for the call.""},""durationSeconds"":{""type"":""integer"",""format"":""int32"",""description"":""The duration of the call in seconds.""},""engagementProperties"":{""type"":""object"",""description"":""Contains additional properties related to the engagement.""},""externalCallId"":{""type"":""string"",""description"":""The unique identifier for the call from an external system.""},""finalCallStatus"":{""type"":""string"",""enum"":[""BUSY"",""CALLING_CRM_USER"",""CANCELED"",""COMPLETED"",""CONNECTING"",""FAILED"",""HOLD"",""IN_PROGRESS"",""MISSED"",""NO_ANSWER"",""QUEUED"",""RINGING"",""UNKNOWN""],""description"":""The final status of the call, with accepted values including: BUSY, CALLING_CRM_USER, CANCELED…""},""fromNumber"":{""type"":""object"",""properties"":{""e164Number"":{""type"":""string"",""description"":""The phone number formatted in E.164 standard.""},""extension"":{""type"":""string"",""description"":""The extension number associated with the phone number.""},""phoneNumberType"":{""type"":""string"",""enum"":[""FIXED_LINE"",""FIXED_LINE_OR_MOBILE"",""MOBILE"",""PAGER"",""PERSONAL_NUMBER"",""PREMIUM_RATE"",""SHARED_COST"",""TOLL_FREE"",""UAN"",""UNKNOWN"",""VOICEMAIL"",""VOIP""],""description"":""The type of phone number, with accepted values including FIXED_LINE, MOBILE, VOIP, and others.""}},""required"":[""e164Number"",""phoneNumberType""]},""potentialRecipientUserIds"":{""type"":""array"",""items"":{""type"":""integer"",""format"":""int32""}},""toNumber"":{""type"":""object"",""properties"":{""e164Number"":{""type"":""string"",""description"":""The phone number formatted in E.164 standard.""},""extension"":{""type"":""string"",""description"":""The extension number associated with the phone number.""},""phoneNumberType"":{""type"":""string"",""enum"":[""FIXED_LINE"",""FIXED_LINE_OR_MOBILE"",""MOBILE"",""PAGER"",""PERSONAL_NUMBER"",""PREMIUM_RATE"",""SHARED_COST"",""TOLL_FREE"",""UAN"",""UNKNOWN"",""VOICEMAIL"",""VOIP""],""description"":""The type of phone number, with accepted values including FIXED_LINE, MOBILE, VOIP, and others.""}},""required"":[""e164Number"",""phoneNumberType""]},""userId"":{""type"":""integer"",""format"":""int32"",""description"":""The ID of the user associated with the call.""}},""required"":[""createEngagement"",""engagementProperties"",""externalCallId"",""finalCallStatus"",""fromNumber"",""potentialRecipientUserIds"",""toNumber""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""mark_call_recording_ready"",""endpoint"":""/crm/extensions/calling/2026-09/recordings/ready"",""method"":""POST"",""outcome"":""Mark call recording ready. This endpoint is used to mark a call recording as ready."",""domain"":""calling"",""requiredParams"":[""engagementId""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""properties"":{""engagementId"":{""type"":""integer"",""format"":""int64"",""description"":""The unique identifier for the engagement associated with the call recording.""}},""required"":[""engagementId""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""get_calling_extension_settings"",""endpoint"":""/crm/extensions/calling/2026-09/{appId}/settings"",""method"":""GET"",""outcome"":""Get calling extension settings. Retrieve the current settings of the calling extension for the specified appId."",""domain"":""calling"",""requiredParams"":[""appId"",""hapikey""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""hapikey"":{""type"":""string"",""description"":""HubSpot developer API key. Required by this operation.""}},""required"":[""hapikey""]}},""description"":""Replace {appId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""create_calling_extension_settings"",""endpoint"":""/crm/extensions/calling/2026-09/{appId}/settings"",""method"":""POST"",""outcome"":""Create calling extension settings. Create new settings for the calling extension associated with the specified appId."",""domain"":""calling"",""requiredParams"":[""appId"",""height"",""isReady"",""name"",""supportsCustomObjects"",""supportsInboundCalling"",""url"",""usesCallingWindow"",""usesRemote"",""width"",""hapikey""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""hapikey"":{""type"":""string"",""description"":""HubSpot developer API key. Required by this operation.""}},""required"":[""hapikey""]},""body"":{""type"":""object"",""properties"":{""height"":{""type"":""integer"",""format"":""int32"",""description"":""Specifies the height of the calling extension interface.""},""isReady"":{""type"":""boolean"",""description"":""Indicates if the calling extension is ready for use.""},""name"":{""type"":""string"",""description"":""The name of the calling extension.""},""supportsCustomObjects"":{""type"":""boolean"",""description"":""Indicates if the calling extension supports custom objects.""},""supportsInboundCalling"":{""type"":""boolean"",""description"":""Indicates if the calling extension supports inbound calling.""},""url"":{""type"":""string"",""description"":""The URL associated with the calling extension.""},""usesCallingWindow"":{""type"":""boolean"",""description"":""Indicates if the calling extension uses a separate calling window.""},""usesRemote"":{""type"":""boolean"",""description"":""Indicates if the calling extension uses remote services.""},""width"":{""type"":""integer"",""format"":""int32"",""description"":""Specifies the width of the calling extension interface.""}},""required"":[""height"",""isReady"",""name"",""supportsCustomObjects"",""supportsInboundCalling"",""url"",""usesCallingWindow"",""usesRemote"",""width""]}},""description"":""Replace {appId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""update_calling_extension_settings"",""endpoint"":""/crm/extensions/calling/2026-09/{appId}/settings"",""method"":""PATCH"",""outcome"":""Update calling extension settings. Modify existing calling extension settings for the specified appId."",""domain"":""calling"",""requiredParams"":[""appId"",""hapikey""],""optionalParams"":[""height"",""isReady"",""name"",""supportsCustomObjects"",""supportsInboundCalling"",""url"",""usesCallingWindow"",""usesRemote"",""width""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""hapikey"":{""type"":""string"",""description"":""HubSpot developer API key. Required by this operation.""}},""required"":[""hapikey""]},""body"":{""type"":""object"",""properties"":{""height"":{""type"":""integer"",""format"":""int32"",""description"":""The height setting for the calling extension interface.""},""isReady"":{""type"":""boolean"",""description"":""Specifies whether the calling extension is ready for use.""},""name"":{""type"":""string"",""description"":""The name of the calling extension.""},""supportsCustomObjects"":{""type"":""boolean"",""description"":""Indicates if the calling extension supports custom objects.""},""supportsInboundCalling"":{""type"":""boolean"",""description"":""Indicates if the calling extension supports inbound calling.""},""url"":{""type"":""string"",""description"":""The URL associated with the calling extension settings.""},""usesCallingWindow"":{""type"":""boolean"",""description"":""Indicates if the calling extension uses a calling window.""},""usesRemote"":{""type"":""boolean"",""description"":""Indicates if the calling extension uses a remote connection.""},""width"":{""type"":""integer"",""format"":""int32"",""description"":""The width setting for the calling extension interface.""}}}},""description"":""Replace {appId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""delete_calling_extension_settings"",""endpoint"":""/crm/extensions/calling/2026-09/{appId}/settings"",""method"":""DELETE"",""outcome"":""Delete calling extension settings. Remove the calling extension settings associated with the specified appId."",""domain"":""calling"",""requiredParams"":[""appId"",""hapikey""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""hapikey"":{""type"":""string"",""description"":""HubSpot developer API key. Required by this operation.""}},""required"":[""hapikey""]}},""description"":""Replace {appId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""get_channel_connection_settings"",""endpoint"":""/crm/extensions/calling/2026-09/{appId}/settings/channel-connection"",""method"":""GET"",""outcome"":""Get channel connection settings. Access the current channel connection settings for the specified app."",""domain"":""calling"",""requiredParams"":[""appId"",""hapikey""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""hapikey"":{""type"":""string"",""description"":""HubSpot developer API key. Required by this operation.""}},""required"":[""hapikey""]}},""description"":""Replace {appId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""create_channel_connection_settings"",""endpoint"":""/crm/extensions/calling/2026-09/{appId}/settings/channel-connection"",""method"":""POST"",""outcome"":""Create channel connection settings. Establish new channel connection settings for the specified app."",""domain"":""calling"",""requiredParams"":[""appId"",""isReady"",""url"",""hapikey""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""hapikey"":{""type"":""string"",""description"":""HubSpot developer API key. Required by this operation.""}},""required"":[""hapikey""]},""body"":{""type"":""object"",""properties"":{""isReady"":{""type"":""boolean"",""description"":""Indicates whether the channel connection settings are ready.""},""url"":{""type"":""string"",""description"":""The URL associated with the channel connection settings.""}},""required"":[""isReady"",""url""]}},""description"":""Replace {appId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""update_channel_connection_settings"",""endpoint"":""/crm/extensions/calling/2026-09/{appId}/settings/channel-connection"",""method"":""PATCH"",""outcome"":""Update channel connection settings. Modify the existing channel connection settings for the specified app."",""domain"":""calling"",""requiredParams"":[""appId"",""hapikey""],""optionalParams"":[""isReady"",""url""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""hapikey"":{""type"":""string"",""description"":""HubSpot developer API key. Required by this operation.""}},""required"":[""hapikey""]},""body"":{""type"":""object"",""properties"":{""isReady"":{""type"":""boolean"",""description"":""Indicates whether the channel connection settings are ready.""},""url"":{""type"":""string"",""description"":""The URL for the channel connection settings.""}}}},""description"":""Replace {appId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""delete_channel_connection_settings"",""endpoint"":""/crm/extensions/calling/2026-09/{appId}/settings/channel-connection"",""method"":""DELETE"",""outcome"":""Delete channel connection settings. Delete the channel connection settings associated with the specified app."",""domain"":""calling"",""requiredParams"":[""appId"",""hapikey""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""hapikey"":{""type"":""string"",""description"":""HubSpot developer API key. Required by this operation.""}},""required"":[""hapikey""]}},""description"":""Replace {appId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""create_call_transcript"",""endpoint"":""/crm/extensions/calling/2026-09/transcripts"",""method"":""POST"",""outcome"":""Create call transcript. Create a new transcript for a call in your HubSpot account."",""domain"":""calling"",""requiredParams"":[""engagementId"",""transcriptCreateUtterances""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""body"":{""type"":""object"",""properties"":{""engagementId"":{""type"":""integer"",""format"":""int64"",""description"":""The unique identifier for the engagement associated with this transcript.""},""transcriptCreateUtterances"":{""type"":""array"",""description"":""An array of utterances that make up the transcript."",""items"":{""type"":""object"",""properties"":{""endTimeMillis"":{""type"":""integer"",""format"":""int64"",""description"":""The end time of the utterance in milliseconds, represented as an integer.""},""languageCode"":{""type"":""string"",""description"":""The language code of the utterance, represented as a string.""},""speaker"":{""type"":""object""},""startTimeMillis"":{""type"":""integer"",""format"":""int64"",""description"":""The start time of the utterance in milliseconds, represented as an integer.""},""text"":{""type"":""string"",""description"":""The content of the utterance as a string.""}},""required"":[""endTimeMillis"",""speaker"",""startTimeMillis"",""text""]}}},""required"":[""engagementId"",""transcriptCreateUtterances""]}},""description"":""Send query inputs as query_params and the payload as body.""}},
        {""cid"":""get_call_transcript"",""endpoint"":""/crm/extensions/calling/2026-09/transcripts/{transcriptId}"",""method"":""GET"",""outcome"":""Get call transcript. Retrieve a specific call transcript by its unique identifier."",""domain"":""calling"",""requiredParams"":[""transcriptId""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{},""description"":""Replace {transcriptId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""delete_call_transcript"",""endpoint"":""/crm/extensions/calling/2026-09/transcripts/{transcriptId}"",""method"":""DELETE"",""outcome"":""Delete call transcript. Delete a specific call transcript from your HubSpot account using its unique identifier."",""domain"":""calling"",""requiredParams"":[""transcriptId""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{},""description"":""Replace {transcriptId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""get_video_conferencing_settings"",""endpoint"":""/crm/extensions/videoconferencing/2026-09/settings/{appId}"",""method"":""GET"",""outcome"":""Get video conferencing settings. Fetch video conference extension settings for your app"",""domain"":""video_conferencing"",""requiredParams"":[""appId"",""hapikey""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""hapikey"":{""type"":""string"",""description"":""HubSpot developer API key. Required by this operation.""}},""required"":[""hapikey""]}},""description"":""Replace {appId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""save_video_conferencing_settings"",""endpoint"":""/crm/extensions/videoconferencing/2026-09/settings/{appId}"",""method"":""PUT"",""outcome"":""Save video conferencing settings. Create or update video conference extension settings for your app"",""domain"":""video_conferencing"",""requiredParams"":[""appId"",""createMeetingUrl"",""hapikey""],""optionalParams"":[""deleteMeetingUrl"",""fetchAccountsUri"",""updateMeetingUrl"",""userVerifyUrl""],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""hapikey"":{""type"":""string"",""description"":""HubSpot developer API key. Required by this operation.""}},""required"":[""hapikey""]},""body"":{""type"":""object"",""properties"":{""createMeetingUrl"":{""type"":""string"",""description"":""A string representing the URL used to create a new meeting. This property is required.""},""deleteMeetingUrl"":{""type"":""string"",""description"":""A string representing the URL used to delete a meeting.""},""fetchAccountsUri"":{""type"":""string"",""description"":""A string representing the URI used to fetch account information.""},""updateMeetingUrl"":{""type"":""string"",""description"":""A string representing the URL used to update an existing meeting.""},""userVerifyUrl"":{""type"":""string"",""description"":""A string representing the URL used to verify a user's identity.""}},""required"":[""createMeetingUrl""]}},""description"":""Replace {appId} in the endpoint. Send query inputs as query_params and the payload as body.""}},
        {""cid"":""delete_video_conferencing_settings"",""endpoint"":""/crm/extensions/videoconferencing/2026-09/settings/{appId}"",""method"":""DELETE"",""outcome"":""Delete video conferencing settings. Delete video conference extension settings for your app"",""domain"":""video_conferencing"",""requiredParams"":[""appId"",""hapikey""],""optionalParams"":[],""schema"":{""type"":""object"",""properties"":{""query_params"":{""type"":""object"",""properties"":{""hapikey"":{""type"":""string"",""description"":""HubSpot developer API key. Required by this operation.""}},""required"":[""hapikey""]}},""description"":""Replace {appId} in the endpoint. Send query inputs as query_params and the payload as body.""}}
    ]";

    // ── Entry Point ──────────────────────────────────────────────────────

    public override async Task<HttpResponseMessage> ExecuteAsync()
    {
        NormalizeAuthorization();

        // Standard operations pass straight through with the normalized token
        if (!string.Equals(this.Context.OperationId, "InvokeMCP", StringComparison.OrdinalIgnoreCase))
        {
            return await this.Context.SendAsync(this.Context.Request, this.CancellationToken).ConfigureAwait(false);
        }

        var correlationId = Guid.NewGuid().ToString();
        var startTime = DateTime.UtcNow;

        // 1. Create the handler
        var handler = new McpRequestHandler(Options);

        // 2. Register mission control tools (scan, launch, sequence)
        MissionControl.RegisterMission(handler, McOptions, CAPABILITY_INDEX, this);

        // 3. Register any additional custom tools
        RegisterCustomTools(handler);

        // 4. Wire up logging (optional)
        handler.OnLog = (eventName, data) =>
        {
            this.Context.Logger.LogInformation($"[{correlationId}] {eventName}");
            _ = LogToAppInsights(eventName, data, correlationId);
        };

        // 5. Handle the request
        var body = await this.Context.Request.Content.ReadAsStringAsync().ConfigureAwait(false);
        var result = await handler.HandleAsync(
            body,
            McpTransportHeaders.FromRequest(this.Context.Request),
            this.CancellationToken).ConfigureAwait(false);

        var duration = DateTime.UtcNow - startTime;
        this.Context.Logger.LogInformation($"[{correlationId}] Completed in {duration.TotalMilliseconds}ms");

        // 6. Return the response
        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(result, Encoding.UTF8, "application/json")
        };
    }

    // ── Custom Tools (Optional) ──────────────────────────────────────────
    //
    //    Add any connector-specific tools beyond scan/launch/sequence here.
    //    These appear alongside the mission control tools in tools/list.
    //

    private void RegisterCustomTools(McpRequestHandler handler)
    {
        // TODO: Add custom tools here if needed
        //
        // handler.AddTool("describe_object", "Get live field-level schema for a specific resource.",
        //     schema: s => s.String("object", "The API resource name", required: true),
        //     handler: async (args, ct) =>
        //     {
        //         var obj = args.Value<string>("object");
        //         return await SendExternalRequestAsync(HttpMethod.Get, $"{McOptions.BaseApiUrl}/describe/{obj}");
        //     });
    }

    // ── Smart Defaults (Optional) ────────────────────────────────────────
    //
    //    Uncomment and customize to add domain-specific parameter defaults.
    //    These run before every invoke call and can inject query parameters.
    //
    //    Example - auto-add date range for calendar endpoints:
    //
    //    static Script()
    //    {
    //        McOptions.SmartDefaults = new Dictionary<string, Action<string, JObject>>
    //        {
    //            ["/calendar"] = (endpoint, queryParams) =>
    //            {
    //                if (queryParams["startDate"] == null)
    //                    queryParams["startDate"] = DateTime.UtcNow.Date.ToString("yyyy-MM-dd");
    //                if (queryParams["endDate"] == null)
    //                    queryParams["endDate"] = DateTime.UtcNow.Date.AddDays(7).ToString("yyyy-MM-dd");
    //            }
    //        };
    //    }

    // ── Helpers ────────────────────────────────────────────────────────────

    /// <summary>
    /// Access-token connections send the pasted token as-is. HubSpot expects a Bearer scheme,
    /// so add it when missing. OAuth connections already send "Bearer ...".
    /// </summary>
    private void NormalizeAuthorization()
    {
        try
        {
            var headers = this.Context.Request.Headers;
            if (!headers.TryGetValues("Authorization", out var values)) return;

            var raw = (values.FirstOrDefault() ?? "").Trim();
            if (raw.Length == 0) return;

            var space = raw.IndexOf(' ');
            if (space > 0 && string.Equals(raw.Substring(0, space), "Bearer", StringComparison.OrdinalIgnoreCase)) return;

            headers.Remove("Authorization");
            headers.TryAddWithoutValidation("Authorization", "Bearer " + raw);
        }
        catch { }
    }

    /// <summary>
    /// Send a request to an external API.
    /// Forwards the connector's Authorization header and handles response parsing.
    /// </summary>
    private async Task<JObject> SendExternalRequestAsync(HttpMethod method, string url, JObject body = null)
    {
        var request = new HttpRequestMessage(method, url);

        if (this.Context.Request.Headers.Authorization != null)
            request.Headers.Authorization = this.Context.Request.Headers.Authorization;

        request.Headers.Accept.Add(new System.Net.Http.Headers.MediaTypeWithQualityHeaderValue("application/json"));

        if (body != null && (method == HttpMethod.Post || method.Method == "PATCH" || method.Method == "PUT"))
            request.Content = new StringContent(body.ToString(Newtonsoft.Json.Formatting.None), Encoding.UTF8, "application/json");

        var response = await this.Context.SendAsync(request, this.CancellationToken).ConfigureAwait(false);
        var content = await response.Content.ReadAsStringAsync().ConfigureAwait(false);

        if (!response.IsSuccessStatusCode)
            throw new Exception($"API request failed ({(int)response.StatusCode}): {content}");

        if (string.IsNullOrWhiteSpace(content))
            return new JObject { ["success"] = true, ["status"] = (int)response.StatusCode };

        try { return JObject.Parse(content); }
        catch { return new JObject { ["text"] = content }; }
    }

    /// <summary>Get a required string argument; throws ArgumentException if missing.</summary>
    private static string RequireArgument(JObject args, string name)
    {
        var value = args?[name]?.ToString();
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException($"'{name}' is required");
        return value;
    }

    /// <summary>Get an optional string argument with a default fallback.</summary>
    private static string GetArgument(JObject args, string name, string defaultValue = null)
    {
        var value = args?[name]?.ToString();
        return string.IsNullOrWhiteSpace(value) ? defaultValue : value;
    }

    // ── Application Insights (Optional) ──────────────────────────────────

    private async Task LogToAppInsights(string eventName, object properties, string correlationId)
    {
        try
        {
            var instrumentationKey = ExtractConnectionStringPart(APP_INSIGHTS_CONNECTION_STRING, "InstrumentationKey");
            var ingestionEndpoint = ExtractConnectionStringPart(APP_INSIGHTS_CONNECTION_STRING, "IngestionEndpoint")
                ?? "https://dc.services.visualstudio.com/";

            if (string.IsNullOrEmpty(instrumentationKey))
                return;

            var propsDict = new Dictionary<string, string>
            {
                ["ServerName"] = Options.ServerInfo.Name,
                ["ServerVersion"] = Options.ServerInfo.Version,
                ["CorrelationId"] = correlationId
            };

            if (properties != null)
            {
                var propsJson = JsonConvert.SerializeObject(properties);
                var propsObj = JObject.Parse(propsJson);
                foreach (var prop in propsObj.Properties())
                    propsDict[prop.Name] = prop.Value?.ToString() ?? "";
            }

            var telemetryData = new
            {
                name = $"Microsoft.ApplicationInsights.{instrumentationKey}.Event",
                time = DateTime.UtcNow.ToString("o"),
                iKey = instrumentationKey,
                data = new
                {
                    baseType = "EventData",
                    baseData = new { ver = 2, name = eventName, properties = propsDict }
                }
            };

            var json = JsonConvert.SerializeObject(telemetryData);
            var telemetryUrl = new Uri(ingestionEndpoint.TrimEnd('/') + "/v2/track");

            var telemetryRequest = new HttpRequestMessage(HttpMethod.Post, telemetryUrl)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            };

            await this.Context.SendAsync(telemetryRequest, this.CancellationToken).ConfigureAwait(false);
        }
        catch { }
    }

    private static string ExtractConnectionStringPart(string connectionString, string key)
    {
        if (string.IsNullOrEmpty(connectionString)) return null;
        var prefix = key + "=";
        var parts = connectionString.Split(';');
        foreach (var part in parts)
        {
            if (part.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                return part.Substring(prefix.Length);
        }
        return null;
    }
}

// ╔══════════════════════════════════════════════════════════════════════════════╗
// ║  SECTION 2: MCP FRAMEWORK + ORCHESTRATION ENGINE                           ║
// ║                                                                            ║
// ║  Built-in McpRequestHandler (MCP 2026-07-28, dual-era) plus the mission     ║
// ║  control classes: MissionControlOptions, CapabilityIndex, ApiProxy,        ║
// ║  McpChainClient, DiscoveryEngine, MissionControl.                          ║
// ║                                                                            ║
// ║  2026-07-28 removed the initialize handshake and made MCP stateless: every ║
// ║  request carries its own protocol version, identity, and capabilities in   ║
// ║  _meta. Power Platform connectors are stateless by construction, so the    ║
// ║  runtime and the protocol now agree rather than fight.                     ║
// ║                                                                            ║
// ║  The handler serves BOTH eras from one endpoint. Era is chosen per         ║
// ║  request; Copilot Studio is a legacy client and is answered exactly as it  ║
// ║  was before this revision.                                                 ║
// ║                                                                            ║
// ║  McpChainClient is a dual-era MCP CLIENT: this connector also calls out    ║
// ║  to an external MCP server in McpChain discovery mode.                     ║
// ║                                                                            ║
// ║  Do not modify unless extending the framework itself.                      ║
// ╚══════════════════════════════════════════════════════════════════════════════╝

// ── Protocol Constants ───────────────────────────────────────────────────────

/// <summary>Reserved _meta keys, extension identifiers, and URI schemes defined by MCP.</summary>
public static class McpKeys
{
    public const string ProtocolVersion = "io.modelcontextprotocol/protocolVersion";
    public const string ClientInfo = "io.modelcontextprotocol/clientInfo";
    public const string ClientCapabilities = "io.modelcontextprotocol/clientCapabilities";
    public const string ServerInfo = "io.modelcontextprotocol/serverInfo";
    public const string LogLevel = "io.modelcontextprotocol/logLevel";
    public const string SubscriptionId = "io.modelcontextprotocol/subscriptionId";

    // Official extensions, advertised through capabilities.extensions.
    public const string ExtensionTasks = "io.modelcontextprotocol/tasks";
    public const string ExtensionUi = "io.modelcontextprotocol/ui";

    // Agent Skills over MCP.
    public const string SkillScheme = "skill://";
    public const string SkillIndexUri = "skill://index.json";
}

// ── Configuration Types ──────────────────────────────────────────────────────

/// <summary>Server identity reported by server/discover and in each result's _meta.</summary>
public class McpServerInfo
{
    public string Name { get; set; } = "mcp-server";
    public string Version { get; set; } = "1.0.0";
    public string Title { get; set; }
    public string Description { get; set; }

    /// <summary>Optional icons array, per the icons field in the MCP base spec.</summary>
    public JArray Icons { get; set; }
}

/// <summary>Capabilities advertised by server/discover and initialize.</summary>
public class McpCapabilities
{
    public bool Tools { get; set; } = true;
    public bool Resources { get; set; }
    public bool Prompts { get; set; }
    public bool Completions { get; set; }

    /// <summary>Deprecated in 2026-07-28. Advertised to legacy clients only.</summary>
    public bool Logging { get; set; }

    /// <summary>
    /// Optional extension map keyed by extension identifier, for example
    /// { "io.modelcontextprotocol/ui": { "mimeTypes": [ "text/html;profile=mcp-app" ] } }.
    /// </summary>
    public JObject Extensions { get; set; }
}

/// <summary>Top-level configuration for the MCP handler.</summary>
public class McpServerOptions
{
    public McpServerInfo ServerInfo { get; set; } = new McpServerInfo();

    /// <summary>Preferred revision. Listed first by server/discover.</summary>
    public string ProtocolVersion { get; set; } = "2026-07-28";

    /// <summary>Every revision this server accepts. Must contain ProtocolVersion.</summary>
    public List<string> SupportedProtocolVersions { get; set; } =
        new List<string> { "2026-07-28", "2025-11-25", "2025-06-18" };

    public McpCapabilities Capabilities { get; set; } = new McpCapabilities();

    /// <summary>Natural-language guidance for the model, returned by server/discover.</summary>
    public string Instructions { get; set; }

    // ── Cache hints (2026-07-28 CacheableResult) ──────────────────────────

    /// <summary>Freshness hint in milliseconds for tools/prompts/resources list results.</summary>
    public int ListCacheTtlMs { get; set; } = 300000;

    /// <summary>"public" when list results are identical for every caller, otherwise "private".</summary>
    public string ListCacheScope { get; set; } = "public";

    public int ResourceCacheTtlMs { get; set; } = 60000;

    /// <summary>"private" by default: resource content commonly varies by authenticated user.</summary>
    public string ResourceCacheScope { get; set; } = "private";

    public int DiscoverCacheTtlMs { get; set; } = 3600000;

    /// <summary>
    /// Compare the Mcp-Method and Mcp-Name headers against the request body and reject a
    /// mismatch with HeaderMismatch. Absent headers are ignored, because the Power Platform
    /// gateway makes no guarantee that it forwards them.
    /// </summary>
    public bool ValidateRequestHeaders { get; set; } = true;
}

// ── Transport Headers ────────────────────────────────────────────────────────

/// <summary>
/// The Streamable HTTP headers the framework cares about. Captured in the connector
/// entry point and handed to HandleAsync so the framework never touches ScriptBase.
/// </summary>
public class McpTransportHeaders
{
    public string ProtocolVersion { get; set; }
    public string Method { get; set; }
    public string Name { get; set; }

    public static McpTransportHeaders FromRequest(HttpRequestMessage request)
    {
        var headers = new McpTransportHeaders();
        if (request == null) return headers;

        headers.ProtocolVersion = FirstOrNull(request, "MCP-Protocol-Version");
        headers.Method = FirstOrNull(request, "Mcp-Method");
        headers.Name = FirstOrNull(request, "Mcp-Name");
        return headers;
    }

    private static string FirstOrNull(HttpRequestMessage request, string headerName)
    {
        IEnumerable<string> values;
        if (!request.Headers.TryGetValues(headerName, out values)) return null;
        foreach (var value in values) return value;
        return null;
    }
}

// ── Request Context ──────────────────────────────────────────────────────────

/// <summary>
/// Everything the framework knows about one request. This replaces the connection
/// state that 2026-07-28 removed: era, negotiated version, client identity, and the
/// answers a client attaches when it retries a multi round-trip request.
/// </summary>
public class McpRequestContext
{
    public JToken Id { get; set; }
    public string Method { get; set; }

    /// <summary>True when the caller speaks 2026-07-28 or later.</summary>
    public bool IsModern { get; set; }

    public string ProtocolVersion { get; set; }
    public JObject ClientInfo { get; set; }
    public JObject ClientCapabilities { get; set; }
    public string LogLevel { get; set; }

    /// <summary>Answers supplied on an MRTR retry, keyed by input request name.</summary>
    public JObject InputResponses { get; set; }

    /// <summary>Opaque state handed back with a previous input_required result.</summary>
    public string RequestState { get; set; }

    /// <summary>True when the client declared the given extension identifier.</summary>
    public bool SupportsExtension(string extensionId)
    {
        var extensions = ClientCapabilities?["extensions"] as JObject;
        return extensions != null && extensions[extensionId] != null;
    }
}

// ── Agent Skills ─────────────────────────────────────────────────────────────

/// <summary>One resource file bundled with a skill.</summary>
internal class McpSkillResource
{
    public string Path { get; set; }
    public string Description { get; set; }
    public string MimeType { get; set; }
    public Func<string> Content { get; set; }
}

/// <summary>Fluent collector for a skill's sibling resource files.</summary>
public class McpSkillResourceBuilder
{
    internal readonly List<McpSkillResource> Resources = new List<McpSkillResource>();

    /// <summary>
    /// Add a file served alongside SKILL.md. Use the relative path the skill body
    /// references, for example "references/policy.md" or "assets/template.md".
    /// </summary>
    public McpSkillResourceBuilder Resource(string path, string description, Func<string> content, string mimeType = "text/markdown")
    {
        Resources.Add(new McpSkillResource
        {
            Path = path,
            Description = description,
            MimeType = mimeType,
            Content = content
        });
        return this;
    }
}

internal class McpSkillDefinition
{
    public string Name { get; set; }
    public string Description { get; set; }
    public string Instructions { get; set; }
    public string License { get; set; }
    public string Compatibility { get; set; }
    public JObject Metadata { get; set; }
    public List<McpSkillResource> Resources { get; set; } = new List<McpSkillResource>();

    public string SkillUri { get { return McpKeys.SkillScheme + Name + "/SKILL.md"; } }

    public string ResourceUri(string path) { return McpKeys.SkillScheme + Name + "/" + path; }

    /// <summary>Render SKILL.md: YAML frontmatter followed by the markdown body.</summary>
    public string RenderSkillMarkdown()
    {
        var sb = new StringBuilder();
        sb.Append("---\n");
        sb.Append("name: ").Append(Name).Append('\n');
        sb.Append("description: ").Append(EscapeYaml(Description)).Append('\n');

        if (!string.IsNullOrWhiteSpace(License))
            sb.Append("license: ").Append(EscapeYaml(License)).Append('\n');

        if (!string.IsNullOrWhiteSpace(Compatibility))
            sb.Append("compatibility: ").Append(EscapeYaml(Compatibility)).Append('\n');

        if (Metadata != null && Metadata.Count > 0)
        {
            sb.Append("metadata:\n");
            foreach (var prop in Metadata.Properties())
                sb.Append("  ").Append(prop.Name).Append(": ").Append(EscapeYaml(prop.Value?.ToString())).Append('\n');
        }

        sb.Append("---\n\n");
        sb.Append(Instructions ?? string.Empty);
        return sb.ToString();
    }

    /// <summary>Quote any scalar that would otherwise break the frontmatter block.</summary>
    private static string EscapeYaml(string value)
    {
        if (string.IsNullOrEmpty(value)) return "\"\"";
        var flattened = value.Replace("\r", " ").Replace("\n", " ").Trim();
        return "\"" + flattened.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
    }
}

// ── Mission Control Configuration ────────────────────────────────────────────

public enum DiscoveryMode { Static, Hybrid, McpChain }
public enum BatchMode { Sequential, BatchEndpoint }

public class MissionControlOptions
{
    /// <summary>Service name used in tool names (scan_{ServiceName}, launch_{ServiceName}).</summary>
    public string ServiceName { get; set; } = "api";

    /// <summary>Discovery mode: Static (embedded index), Hybrid (index + describe), McpChain (external MCP).</summary>
    public DiscoveryMode DiscoveryMode { get; set; } = DiscoveryMode.Static;

    /// <summary>Base URL for all API calls (no trailing slash).</summary>
    public string BaseApiUrl { get; set; }

    /// <summary>Default API version appended to URL if set (e.g., "v1.0").</summary>
    public string DefaultApiVersion { get; set; }

    /// <summary>Batch execution mode: Sequential (one at a time) or BatchEndpoint (native $batch).</summary>
    public BatchMode BatchMode { get; set; } = BatchMode.Sequential;

    /// <summary>Path for native batch endpoint (e.g., "/$batch").</summary>
    public string BatchEndpointPath { get; set; } = "/$batch";

    /// <summary>Maximum requests per batch call.</summary>
    public int MaxBatchSize { get; set; } = 20;

    /// <summary>Default page size for GET collection endpoints ($top).</summary>
    public int DefaultPageSize { get; set; } = 25;

    /// <summary>Inject a default page-size parameter on GET collection endpoints.</summary>
    public bool AutoPageSize { get; set; } = true;

    /// <summary>Discovery cache TTL in minutes.</summary>
    public int CacheExpiryMinutes { get; set; } = 10;

    /// <summary>Describe/metadata cache TTL in minutes (Hybrid mode).</summary>
    public int DescribeCacheTTL { get; set; } = 30;

    /// <summary>Maximum results returned by discover tool.</summary>
    public int MaxDiscoverResults { get; set; } = 3;

    /// <summary>Enable response summarization (HTML stripping, truncation). Default true.</summary>
    public bool SummarizeResponses { get; set; } = true;

    /// <summary>Max characters for body/HTML fields in summarization.</summary>
    public int MaxBodyLength { get; set; } = 500;

    /// <summary>Max characters for text fields in summarization.</summary>
    public int MaxTextLength { get; set; } = 1000;

    // Hybrid mode
    /// <summary>Describe endpoint pattern with {resource} placeholder (e.g., "/sobjects/{resource}/describe").</summary>
    public string DescribeEndpointPattern { get; set; }

    // McpChain mode
    /// <summary>External MCP server endpoint URL.</summary>
    public string McpChainEndpoint { get; set; }

    /// <summary>Tool name to call on the external MCP server.</summary>
    public string McpChainToolName { get; set; }

    /// <summary>Query prefix for MCP chain searches (e.g., "Microsoft Graph").</summary>
    public string McpChainQueryPrefix { get; set; }

    /// <summary>Author-defined smart defaults. Key = endpoint pattern substring, Value = action(endpoint, queryParams).</summary>
    public Dictionary<string, Action<string, JObject>> SmartDefaults { get; set; }
}

// ── Capability Entry ─────────────────────────────────────────────────────────

public class CapabilityEntry
{
    public string Cid { get; set; }
    public string Endpoint { get; set; }
    public string Method { get; set; }
    public string Outcome { get; set; }
    public string Domain { get; set; }
    public string[] RequiredParams { get; set; }
    public string[] OptionalParams { get; set; }
    public string SchemaJson { get; set; }
}

// ── Capability Index ─────────────────────────────────────────────────────────

public class CapabilityIndex
{
    private readonly List<CapabilityEntry> _entries;

    public CapabilityIndex(string indexJson)
    {
        _entries = new List<CapabilityEntry>();
        if (string.IsNullOrWhiteSpace(indexJson)) return;

        var array = JArray.Parse(indexJson);
        foreach (var item in array)
        {
            _entries.Add(new CapabilityEntry
            {
                Cid = item.Value<string>("cid") ?? "",
                Endpoint = item.Value<string>("endpoint") ?? "",
                Method = (item.Value<string>("method") ?? "GET").ToUpperInvariant(),
                Outcome = item.Value<string>("outcome") ?? "",
                Domain = item.Value<string>("domain") ?? "",
                RequiredParams = item["requiredParams"]?.ToObject<string[]>() ?? Array.Empty<string>(),
                OptionalParams = item["optionalParams"]?.ToObject<string[]>() ?? Array.Empty<string>(),
                SchemaJson = item["schema"] is JObject schemaObj
                    ? schemaObj.ToString(Newtonsoft.Json.Formatting.None)
                    : item.Value<string>("schemaJson")
            });
        }
    }

    /// <summary>
    /// Search the index by keyword query and optional domain filter.
    /// Scoring: exact cid match (100), domain match (50), keyword overlap on outcome (10 per word).
    /// Returns top N results ordered by score descending.
    /// </summary>
    public List<CapabilityEntry> Search(string query, string domain = null, int maxResults = 3)
    {
        if (string.IsNullOrWhiteSpace(query) && string.IsNullOrWhiteSpace(domain))
            return _entries.Take(maxResults).ToList();

        var queryLower = (query ?? "").ToLowerInvariant();
        var queryWords = queryLower.Split(new[] { ' ', '_', '-', '/', '.' }, StringSplitOptions.RemoveEmptyEntries);
        var domainLower = (domain ?? "").ToLowerInvariant();

        var scored = new List<KeyValuePair<CapabilityEntry, int>>();

        foreach (var entry in _entries)
        {
            int score = 0;
            var cidLower = entry.Cid.ToLowerInvariant();
            var outcomeLower = entry.Outcome.ToLowerInvariant();
            var entryDomainLower = entry.Domain.ToLowerInvariant();
            var endpointLower = entry.Endpoint.ToLowerInvariant();

            // Exact CID match
            if (cidLower == queryLower) score += 100;
            // Partial CID match
            else if (cidLower.Contains(queryLower) || queryLower.Contains(cidLower)) score += 60;

            // Domain filter match
            if (!string.IsNullOrWhiteSpace(domainLower) && entryDomainLower == domainLower) score += 50;
            else if (!string.IsNullOrWhiteSpace(domainLower) && entryDomainLower != domainLower) score -= 20;

            // Keyword overlap on outcome, endpoint, and cid
            foreach (var word in queryWords)
            {
                if (word.Length < 2) continue;
                if (outcomeLower.Contains(word)) score += 10;
                if (cidLower.Contains(word)) score += 15;
                if (endpointLower.Contains(word)) score += 8;
            }

            // Method match (if query contains GET, POST, etc.)
            var methodUpper = entry.Method.ToUpperInvariant();
            if (queryLower.Contains(methodUpper.ToLowerInvariant()) && methodUpper.Length > 2) score += 5;

            if (score > 0) scored.Add(new KeyValuePair<CapabilityEntry, int>(entry, score));
        }

        return scored
            .OrderByDescending(kv => kv.Value)
            .Take(maxResults)
            .Select(kv => kv.Key)
            .ToList();
    }

    /// <summary>Get a specific capability by CID (exact match).</summary>
    public CapabilityEntry Get(string cid)
    {
        return _entries.FirstOrDefault(e =>
            string.Equals(e.Cid, cid, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Get all entries in the index.</summary>
    public List<CapabilityEntry> GetAll() => new List<CapabilityEntry>(_entries);

    /// <summary>Total number of indexed capabilities.</summary>
    public int Count => _entries.Count;
}

// ── Cache Infrastructure ─────────────────────────────────────────────────────

internal class CacheEntry
{
    public JObject Result { get; set; }
    public DateTime Expiry { get; set; }
}

// ── API Proxy ────────────────────────────────────────────────────────────────

public class ApiProxy
{
    private readonly MissionControlOptions _options;
    private const int MAX_RETRIES = 3;

    // Common collection endpoint patterns for auto-$top injection
    private static readonly string[] CollectionPatterns = new[]
    {
        "/messages", "/events", "/users", "/groups", "/teams", "/channels",
        "/members", "/children", "/items", "/lists", "/tasks", "/contacts",
        "/calendars", "/drives", "/sites", "/records", "/customers", "/orders",
        "/products", "/invoices", "/accounts", "/leads", "/cases", "/tickets"
    };

    public ApiProxy(MissionControlOptions options)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
    }

    /// <summary>
    /// Execute a single API request. Forwards auth, applies smart defaults,
    /// handles retries, and summarizes responses.
    /// </summary>
    public async Task<JObject> InvokeAsync(
        ScriptBase context,
        string endpoint,
        string method,
        JObject body = null,
        JObject queryParams = null,
        string apiVersion = null,
        CapabilityIndex index = null)
    {
        // Validate endpoint (warn but allow unknown)
        string warning = null;
        if (index != null)
        {
            var match = index.GetAll().Any(e =>
                string.Equals(e.Endpoint, endpoint, StringComparison.OrdinalIgnoreCase) ||
                EndpointMatchesPattern(e.Endpoint, endpoint));
            if (!match)
                warning = $"Endpoint '{endpoint}' is not in the capability index. Proceeding anyway.";
        }

        // Build URL
        var url = BuildUrl(endpoint, method, queryParams, apiVersion);

        // Execute with retry
        return await ExecuteWithRetryAsync(context, url, method, body, warning).ConfigureAwait(false);
    }

    /// <summary>
    /// Execute multiple API requests. Sequential mode: one at a time, in order.
    /// BatchEndpoint mode: single POST to $batch path.
    /// </summary>
    public async Task<JObject> BatchInvokeAsync(
        ScriptBase context,
        JArray requests,
        string apiVersion = null,
        CapabilityIndex index = null)
    {
        if (requests == null || requests.Count == 0)
            return CreateErrorResult("batch_empty", "No requests provided",
                "Provide at least one request in the requests array.",
                "The requests array is empty.");

        if (requests.Count > _options.MaxBatchSize)
            return CreateErrorResult("batch_too_large",
                $"Batch exceeds maximum size of {_options.MaxBatchSize}",
                $"Split into batches of {_options.MaxBatchSize} or fewer.",
                $"Too many requests. Maximum is {_options.MaxBatchSize}, got {requests.Count}.");

        if (_options.BatchMode == BatchMode.BatchEndpoint)
            return await ExecuteBatchEndpointAsync(context, requests, apiVersion).ConfigureAwait(false);

        return await ExecuteSequentialBatchAsync(context, requests, apiVersion, index).ConfigureAwait(false);
    }

    /// <summary>Strip HTML tags, decode entities, collapse whitespace, truncate.</summary>
    public void SummarizeResponse(JToken token)
    {
        if (!_options.SummarizeResponses) return;
        SummarizeToken(token, _options.MaxBodyLength, _options.MaxTextLength);
    }

    // ── Private: URL Building ────────────────────────────────────────────

    private string BuildUrl(string endpoint, string method, JObject queryParams, string apiVersion)
    {
        var baseUrl = _options.BaseApiUrl?.TrimEnd('/') ?? "";
        var version = apiVersion ?? _options.DefaultApiVersion;

        // Build path
        var path = endpoint?.TrimStart('/') ?? "";
        string url;
        if (!string.IsNullOrWhiteSpace(version) && !baseUrl.Contains(version))
            url = $"{baseUrl}/{version}/{path}";
        else
            url = $"{baseUrl}/{path}";

        // Apply smart defaults
        queryParams = queryParams ?? new JObject();
        ApplySmartDefaults(endpoint, method, queryParams);

        // Build query string
        var queryParts = new List<string>();
        foreach (var prop in queryParams.Properties())
        {
            var val = prop.Value?.ToString();
            if (!string.IsNullOrWhiteSpace(val))
                queryParts.Add($"{Uri.EscapeDataString(prop.Name)}={Uri.EscapeDataString(val)}");
        }

        if (queryParts.Count > 0)
            url += (url.Contains("?") ? "&" : "?") + string.Join("&", queryParts);

        return url;
    }

    private void ApplySmartDefaults(string endpoint, string method, JObject queryParams)
    {
        var endpointLower = (endpoint ?? "").ToLowerInvariant();
        var methodUpper = (method ?? "GET").ToUpperInvariant();

        // Built-in: $top for GET collection endpoints
        if (_options.AutoPageSize && methodUpper == "GET" && IsCollectionEndpoint(endpointLower))
        {
            if (queryParams["$top"] == null && queryParams["top"] == null &&
                queryParams["per_page"] == null && queryParams["limit"] == null &&
                queryParams["pageSize"] == null)
            {
                queryParams["$top"] = _options.DefaultPageSize;
            }
        }

        // Author-defined smart defaults
        if (_options.SmartDefaults != null)
        {
            foreach (var kvp in _options.SmartDefaults)
            {
                if (endpointLower.Contains(kvp.Key.ToLowerInvariant()))
                    kvp.Value?.Invoke(endpoint, queryParams);
            }
        }
    }

    private bool IsCollectionEndpoint(string endpointLower)
    {
        // Ends with a collection name (not an ID segment)
        var lastSegment = endpointLower.Split('/').LastOrDefault() ?? "";
        if (lastSegment.StartsWith("{") || Guid.TryParse(lastSegment, out _)) return false;

        return CollectionPatterns.Any(p => endpointLower.EndsWith(p, StringComparison.OrdinalIgnoreCase))
            || (lastSegment.Length > 2 && !lastSegment.Contains("{"));
    }

    private static bool EndpointMatchesPattern(string pattern, string endpoint)
    {
        var patternParts = pattern.Split('/');
        var endpointParts = endpoint.Split('/');
        if (patternParts.Length != endpointParts.Length) return false;

        for (int i = 0; i < patternParts.Length; i++)
        {
            if (patternParts[i].StartsWith("{") && patternParts[i].EndsWith("}")) continue;
            if (!string.Equals(patternParts[i], endpointParts[i], StringComparison.OrdinalIgnoreCase)) return false;
        }
        return true;
    }

    // ── Private: HTTP Execution ──────────────────────────────────────────

    private async Task<JObject> ExecuteWithRetryAsync(
        ScriptBase context, string url, string method,
        JObject body, string warning, int retryCount = 0)
    {
        var httpMethod = new HttpMethod(method.ToUpperInvariant());
        var request = new HttpRequestMessage(httpMethod, url);

        // Forward auth
        if (context.Context.Request.Headers.Authorization != null)
            request.Headers.Authorization = context.Context.Request.Headers.Authorization;

        // Content-Type for write operations
        request.Headers.Accept.Add(new System.Net.Http.Headers.MediaTypeWithQualityHeaderValue("application/json"));

        if (body != null && (httpMethod == HttpMethod.Post || httpMethod.Method == "PATCH" || httpMethod.Method == "PUT"))
            request.Content = new StringContent(body.ToString(Newtonsoft.Json.Formatting.None), Encoding.UTF8, "application/json");

        HttpResponseMessage response;
        try
        {
            response = await context.Context.SendAsync(request, context.CancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            return CreateErrorResult("connection_error", ex.Message,
                "Check that the API is reachable and try again.",
                $"Failed to connect to {url}: {ex.Message}");
        }

        var statusCode = (int)response.StatusCode;
        var responseBody = await response.Content.ReadAsStringAsync().ConfigureAwait(false);

        // 429: Retry with backoff
        if (statusCode == 429 && retryCount < MAX_RETRIES)
        {
            var retryAfter = 5;
            if (response.Headers.TryGetValues("Retry-After", out var retryValues))
            {
                var val = retryValues.FirstOrDefault();
                if (int.TryParse(val, out var seconds))
                    retryAfter = Math.Min(seconds, 30);
            }
            await Task.Delay(retryAfter * 1000).ConfigureAwait(false);
            return await ExecuteWithRetryAsync(context, url, method, body, warning, retryCount + 1).ConfigureAwait(false);
        }

        // Error responses
        if (statusCode == 401 || statusCode == 403)
        {
            return CreateErrorResult("permission_denied", $"HTTP {statusCode}",
                "Check that the access token or OAuth app includes the HubSpot scopes this operation needs and that the HubSpot user has permission.",
                $"Access denied ({statusCode}). You don't have permission for this operation.");
        }

        if (statusCode == 404)
        {
            return CreateErrorResult("not_found", $"HTTP 404",
                "Verify the endpoint path and any resource IDs. Use scan to find the correct endpoint.",
                $"Resource not found at {url}. The endpoint may be incorrect or the resource may not exist.");
        }

        if (statusCode >= 400)
        {
            var errorDetail = "";
            try { errorDetail = JObject.Parse(responseBody)?["message"]?.ToString() ?? responseBody; }
            catch { errorDetail = responseBody; }

            return CreateErrorResult("api_error", $"HTTP {statusCode}: {errorDetail}",
                "Check the request parameters and try again.",
                $"API returned error {statusCode}: {errorDetail}");
        }

        // Success
        JToken data;
        try
        {
            data = string.IsNullOrWhiteSpace(responseBody)
                ? new JObject { ["success"] = true }
                : JToken.Parse(responseBody);
        }
        catch
        {
            data = new JObject { ["text"] = responseBody };
        }

        // Summarize if enabled
        SummarizeResponse(data);

        // Build result
        var result = new JObject
        {
            ["success"] = true,
            ["data"] = data
        };

        // Check for pagination
        if (data is JObject dataObj)
        {
            var nextLink = dataObj.Value<string>("@odata.nextLink")
                ?? dataObj.Value<string>("nextLink")
                ?? dataObj.Value<string>("next_page_url")
                ?? dataObj.Value<string>("next");

            var nextAfter = dataObj.SelectToken("paging.next.after")?.ToString();
            if (!string.IsNullOrWhiteSpace(nextAfter))
            {
                result["hasMore"] = true;
                result["nextAfter"] = nextAfter;
                result["nextPageHint"] = "Call launch again with the same endpoint and add query_params.after set to nextAfter.";
            }
            else if (!string.IsNullOrWhiteSpace(nextLink))
            {
                result["hasMore"] = true;
                result["nextLink"] = nextLink;
                result["nextPageHint"] = $"Call launch again with the nextLink value as the full URL to get the next page.";
            }
        }

        if (!string.IsNullOrWhiteSpace(warning))
            result["warning"] = warning;

        return result;
    }

    // ── Private: Batch Execution ─────────────────────────────────────────

    private async Task<JObject> ExecuteSequentialBatchAsync(
        ScriptBase context, JArray requests, string apiVersion, CapabilityIndex index)
    {
        var responses = new JArray();
        int successCount = 0, errorCount = 0;

        foreach (var req in requests)
        {
            var id = req.Value<string>("id") ?? Guid.NewGuid().ToString("N").Substring(0, 8);
            var endpoint = req.Value<string>("endpoint") ?? "";
            var method = req.Value<string>("method") ?? "GET";
            var body = req["body"] as JObject;
            var qp = req["query_params"] as JObject;

            try
            {
                var result = await InvokeAsync(context, endpoint, method, body, qp, apiVersion, index).ConfigureAwait(false);
                var success = result.Value<bool?>("success") ?? false;
                if (success) successCount++; else errorCount++;

                responses.Add(new JObject
                {
                    ["id"] = id,
                    ["success"] = success,
                    ["status"] = success ? 200 : 400,
                    ["data"] = result
                });
            }
            catch (Exception ex)
            {
                errorCount++;
                responses.Add(new JObject
                {
                    ["id"] = id,
                    ["success"] = false,
                    ["status"] = 500,
                    ["error"] = ex.Message
                });
            }
        }

        return new JObject
        {
            ["success"] = errorCount == 0,
            ["batchSize"] = requests.Count,
            ["successCount"] = successCount,
            ["errorCount"] = errorCount,
            ["responses"] = responses
        };
    }

    private async Task<JObject> ExecuteBatchEndpointAsync(
        ScriptBase context, JArray requests, string apiVersion)
    {
        var baseUrl = _options.BaseApiUrl?.TrimEnd('/') ?? "";
        var version = apiVersion ?? _options.DefaultApiVersion;
        var batchUrl = !string.IsNullOrWhiteSpace(version)
            ? $"{baseUrl}/{version}{_options.BatchEndpointPath}"
            : $"{baseUrl}{_options.BatchEndpointPath}";

        var batchRequests = new JArray();
        foreach (var req in requests)
        {
            var batchReq = new JObject
            {
                ["id"] = req.Value<string>("id") ?? Guid.NewGuid().ToString("N").Substring(0, 8),
                ["method"] = (req.Value<string>("method") ?? "GET").ToUpperInvariant(),
                ["url"] = req.Value<string>("endpoint") ?? ""
            };

            var body = req["body"] as JObject;
            var method = batchReq.Value<string>("method");
            if (body != null && (method == "POST" || method == "PATCH" || method == "PUT"))
            {
                batchReq["body"] = body;
                batchReq["headers"] = new JObject { ["Content-Type"] = "application/json" };
            }

            batchRequests.Add(batchReq);
        }

        var batchBody = new JObject { ["requests"] = batchRequests };
        var httpRequest = new HttpRequestMessage(HttpMethod.Post, batchUrl)
        {
            Content = new StringContent(batchBody.ToString(Newtonsoft.Json.Formatting.None), Encoding.UTF8, "application/json")
        };

        if (context.Context.Request.Headers.Authorization != null)
            httpRequest.Headers.Authorization = context.Context.Request.Headers.Authorization;

        httpRequest.Headers.Accept.Add(new System.Net.Http.Headers.MediaTypeWithQualityHeaderValue("application/json"));

        var response = await context.Context.SendAsync(httpRequest, context.CancellationToken).ConfigureAwait(false);
        var content = await response.Content.ReadAsStringAsync().ConfigureAwait(false);

        JObject batchResponse;
        try { batchResponse = JObject.Parse(content); }
        catch { return CreateErrorResult("batch_parse_error", "Failed to parse batch response", "Try individual requests instead.", content); }

        var batchResponses = batchResponse["responses"] as JArray ?? new JArray();
        var resultResponses = new JArray();
        int successCount = 0, errorCount = 0;

        foreach (var resp in batchResponses)
        {
            var status = resp.Value<int?>("status") ?? 0;
            var success = status >= 200 && status < 300;
            if (success) successCount++; else errorCount++;

            var processed = new JObject
            {
                ["id"] = resp.Value<string>("id"),
                ["status"] = status,
                ["success"] = success
            };

            if (success)
            {
                var bodyData = resp["body"];
                if (bodyData != null) SummarizeResponse(bodyData);
                processed["data"] = bodyData;
            }
            else
            {
                processed["error"] = resp["body"];
            }

            resultResponses.Add(processed);
        }

        return new JObject
        {
            ["success"] = errorCount == 0,
            ["batchSize"] = requests.Count,
            ["successCount"] = successCount,
            ["errorCount"] = errorCount,
            ["responses"] = resultResponses
        };
    }

    // ── Private: Response Summarization ──────────────────────────────────

    private void SummarizeToken(JToken token, int maxBodyLength, int maxTextLength)
    {
        if (token is JObject obj)
        {
            foreach (var prop in obj.Properties().ToList())
            {
                var name = prop.Name.ToLowerInvariant();
                if ((name == "body" || name == "bodypreview" || name == "description") && prop.Value.Type == JTokenType.String)
                {
                    var val = prop.Value.ToString();
                    var stripped = StripHtml(val);
                    if (stripped.Length > maxBodyLength)
                    {
                        obj[prop.Name] = stripped.Substring(0, maxBodyLength) + "...";
                        obj[prop.Name + "_truncated"] = true;
                    }
                    else
                    {
                        obj[prop.Name] = stripped;
                    }
                }
                else if (prop.Value.Type == JTokenType.String)
                {
                    var val = prop.Value.ToString();
                    if (val.Length > maxTextLength)
                    {
                        obj[prop.Name] = val.Substring(0, maxTextLength) + "...";
                        obj[prop.Name + "_truncated"] = true;
                    }
                }
                else if (prop.Value is JObject || prop.Value is JArray)
                {
                    SummarizeToken(prop.Value, maxBodyLength, maxTextLength);
                }
            }
        }
        else if (token is JArray arr)
        {
            foreach (var item in arr)
                SummarizeToken(item, maxBodyLength, maxTextLength);
        }
    }

    /// <summary>Strip HTML tags, decode common entities, collapse whitespace.</summary>
    public static string StripHtml(string html)
    {
        if (string.IsNullOrWhiteSpace(html)) return html ?? "";
        html = Regex.Replace(html, @"<(script|style)[^>]*>.*?</\1>", "", RegexOptions.Singleline | RegexOptions.IgnoreCase);
        html = Regex.Replace(html, @"<[^>]+>", " ");
        html = html.Replace("&nbsp;", " ").Replace("&amp;", "&").Replace("&lt;", "<")
                    .Replace("&gt;", ">").Replace("&quot;", "\"").Replace("&#39;", "'");
        html = Regex.Replace(html, @"\s+", " ").Trim();
        return html;
    }

    // ── Private: Error Helpers ───────────────────────────────────────────

    private static JObject CreateErrorResult(string error, string message, string suggestion, string friendlyMessage)
    {
        return new JObject
        {
            ["success"] = false,
            ["error"] = error,
            ["code"] = error,
            ["message"] = message,
            ["friendlyMessage"] = friendlyMessage,
            ["suggestion"] = suggestion
        };
    }
}

// ── MCP Chain Client ─────────────────────────────────────────────────────────

/// <summary>One upstream MCP response, with enough detail to detect the server's era.</summary>
public class McpUpstreamResponse
{
    public int StatusCode { get; set; }
    public bool IsSuccess { get; set; }
    public JObject Body { get; set; }
}

public class McpChainClient
{
    private static readonly Dictionary<string, CacheEntry> _chainCache =
        new Dictionary<string, CacheEntry>(StringComparer.OrdinalIgnoreCase);

    // Era is a property of the endpoint, not the request, so the probe runs once.
    private static readonly Dictionary<string, bool> _endpointIsLegacy =
        new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Discover capabilities by chaining to an external MCP server.
    ///
    /// This is a DUAL-ERA CLIENT. 2026-07-28 removed the initialize handshake, so a
    /// modern upstream would reject one. It tries the modern path first — a single
    /// tools/call carrying per-request _meta — and falls back to the legacy
    /// initialize handshake only when the response looks like a legacy server.
    /// The era is remembered per endpoint so the probe cost is paid once.
    /// </summary>
    public async Task<JObject> DiscoverAsync(
        ScriptBase context,
        MissionControlOptions options,
        string query,
        string category = null)
    {
        var cacheKey = $"{query}|{category ?? ""}".ToLowerInvariant();

        // Check cache
        if (_chainCache.TryGetValue(cacheKey, out var cached) && cached.Expiry > DateTime.UtcNow)
        {
            var cachedResult = cached.Result.DeepClone() as JObject;
            cachedResult["cached"] = true;
            return cachedResult;
        }

        try
        {
            var endpoint = options.McpChainEndpoint;
            var toolName = options.McpChainToolName;
            var prefix = options.McpChainQueryPrefix ?? "";

            var enhancedQuery = string.IsNullOrWhiteSpace(prefix)
                ? query
                : $"{prefix} {category ?? ""} API {query}".Trim();

            var toolResponse = await CallUpstreamToolAsync(context, endpoint, toolName, enhancedQuery)
                .ConfigureAwait(false);

            // Parse results and extract operations
            var operations = ExtractOperationsFromMcpResponse(toolResponse);

            var result = new JObject
            {
                ["success"] = true,
                ["operationCount"] = operations.Count,
                ["operations"] = operations,
                ["cached"] = false
            };

            // Cache result
            _chainCache[cacheKey] = new CacheEntry
            {
                Result = result.DeepClone() as JObject,
                Expiry = DateTime.UtcNow.AddMinutes(options.CacheExpiryMinutes)
            };

            return result;
        }
        catch (Exception ex)
        {
            return new JObject
            {
                ["success"] = false,
                ["error"] = "mcp_chain_failed",
                ["message"] = ex.Message,
                ["friendlyMessage"] = "Failed to discover operations via external documentation. Try a different query.",
                ["suggestion"] = "Rephrase your query or try invoking a known endpoint directly."
            };
        }
    }

    /// <summary>
    /// Call a tool on the upstream server, negotiating the protocol era.
    ///
    /// Modern first: one tools/call with _meta, no handshake. If that comes back looking
    /// like a legacy server, run the initialize handshake and retry. The decision is a
    /// property of the endpoint rather than the request, so it is cached.
    /// </summary>
    private async Task<JObject> CallUpstreamToolAsync(
        ScriptBase context, string endpoint, string toolName, string query)
    {
        var arguments = new JObject { ["query"] = query };

        bool knownLegacy;
        if (!_endpointIsLegacy.TryGetValue(endpoint, out knownLegacy))
        {
            var modernResult = await SendMcpRequestAsync(
                context, endpoint, BuildToolCall(toolName, arguments, modern: true)).ConfigureAwait(false);

            if (!LooksLegacy(modernResult))
            {
                _endpointIsLegacy[endpoint] = false;
                return modernResult.Body;
            }

            _endpointIsLegacy[endpoint] = true;
        }
        else if (!knownLegacy)
        {
            var modernResult = await SendMcpRequestAsync(
                context, endpoint, BuildToolCall(toolName, arguments, modern: true)).ConfigureAwait(false);
            return modernResult.Body;
        }

        // Legacy path: handshake, acknowledge, then call.
        var initRequest = new JObject
        {
            ["jsonrpc"] = "2.0",
            ["id"] = 1,
            ["method"] = "initialize",
            ["params"] = new JObject
            {
                ["protocolVersion"] = "2025-11-25",
                ["capabilities"] = new JObject(),
                ["clientInfo"] = new JObject
                {
                    ["name"] = "power-mission-control",
                    ["version"] = "1.0.0"
                }
            }
        };
        await SendMcpRequestAsync(context, endpoint, initRequest).ConfigureAwait(false);

        await SendMcpRequestAsync(context, endpoint,
            new JObject { ["jsonrpc"] = "2.0", ["method"] = "notifications/initialized" }).ConfigureAwait(false);

        var legacyResult = await SendMcpRequestAsync(
            context, endpoint, BuildToolCall(toolName, arguments, modern: false)).ConfigureAwait(false);

        return legacyResult.Body;
    }

    private static JObject BuildToolCall(string toolName, JObject arguments, bool modern)
    {
        var parameters = new JObject
        {
            ["name"] = toolName,
            ["arguments"] = arguments
        };

        if (modern)
        {
            parameters["_meta"] = new JObject
            {
                [McpKeys.ProtocolVersion] = "2026-07-28",
                [McpKeys.ClientCapabilities] = new JObject(),
                [McpKeys.ClientInfo] = new JObject
                {
                    ["name"] = "power-mission-control",
                    ["version"] = "1.0.0"
                }
            };
        }

        return new JObject
        {
            ["jsonrpc"] = "2.0",
            ["id"] = 2,
            ["method"] = "tools/call",
            ["params"] = parameters
        };
    }

    /// <summary>
    /// Decide whether a failed modern call came from a legacy server. A recognized modern
    /// JSON-RPC error means the server is modern and simply refused this request, so we
    /// must not fall back. Anything else on a 4xx points at a legacy server.
    /// </summary>
    private static bool LooksLegacy(McpUpstreamResponse response)
    {
        if (response.IsSuccess) return false;

        var code = response.Body?["error"]?["code"]?.Value<int>();

        // -32022 UnsupportedProtocolVersion or -32020 HeaderMismatch: definitely modern.
        if (code == -32022 || code == -32020 || code == -32021) return false;

        return response.StatusCode >= 400 && response.StatusCode < 500;
    }

    private async Task<McpUpstreamResponse> SendMcpRequestAsync(ScriptBase context, string endpoint, JObject request)
    {
        var httpRequest = new HttpRequestMessage(HttpMethod.Post, endpoint)
        {
            Content = new StringContent(request.ToString(Newtonsoft.Json.Formatting.None), Encoding.UTF8, "application/json")
        };
        httpRequest.Headers.Accept.Add(new System.Net.Http.Headers.MediaTypeWithQualityHeaderValue("application/json"));

        // 2026-07-28 requires these on Streamable HTTP so gateways can route on headers.
        var method = request.Value<string>("method");
        if (!string.IsNullOrWhiteSpace(method))
            httpRequest.Headers.TryAddWithoutValidation("Mcp-Method", method);

        var targetName = (request["params"] as JObject)?.Value<string>("name");
        if (!string.IsNullOrWhiteSpace(targetName))
            httpRequest.Headers.TryAddWithoutValidation("Mcp-Name", targetName);

        var metaVersion = (request["params"] as JObject)?["_meta"]?[McpKeys.ProtocolVersion]?.ToString();
        if (!string.IsNullOrWhiteSpace(metaVersion))
            httpRequest.Headers.TryAddWithoutValidation("MCP-Protocol-Version", metaVersion);

        var response = await context.Context.SendAsync(httpRequest, context.CancellationToken).ConfigureAwait(false);
        var content = await response.Content.ReadAsStringAsync().ConfigureAwait(false);

        JObject body;
        try { body = JObject.Parse(content); }
        catch { body = new JObject { ["text"] = content }; }

        return new McpUpstreamResponse
        {
            StatusCode = (int)response.StatusCode,
            IsSuccess = response.IsSuccessStatusCode && body["error"] == null,
            Body = body
        };
    }

    /// <summary>
    /// Extract API operations from MCP tool response using regex patterns.
    /// Looks for HTTP method + endpoint path patterns in the response text.
    /// </summary>
    private JArray ExtractOperationsFromMcpResponse(JObject response)
    {
        var operations = new JArray();
        var contentArray = response?["result"]?["content"] as JArray;
        if (contentArray == null) return operations;

        var fullText = "";
        foreach (var content in contentArray)
        {
            if (content.Value<string>("type") == "text")
                fullText += content.Value<string>("text") + "\n";
        }

        // Regex patterns to extract HTTP method + endpoint from documentation
        var patterns = new[]
        {
            @"(GET|POST|PATCH|PUT|DELETE)\s+(/[\w\{\}/\-\.]+)",
            @"(?:endpoint|path|url|route):\s*[`""']?(/[\w\{\}/\-\.]+)[`""']?",
            @"```\s*(GET|POST|PATCH|PUT|DELETE)\s+(/[\w\{\}/\-\.]+)"
        };

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var pattern in patterns)
        {
            var matches = Regex.Matches(fullText, pattern, RegexOptions.IgnoreCase);
            foreach (Match match in matches)
            {
                string httpMethod, path;
                if (match.Groups.Count >= 3)
                {
                    httpMethod = match.Groups[1].Value.ToUpperInvariant();
                    path = match.Groups[2].Value;
                }
                else
                {
                    httpMethod = "GET";
                    path = match.Groups[1].Value;
                }

                var key = $"{httpMethod} {path}";
                if (seen.Contains(key)) continue;
                seen.Add(key);

                operations.Add(new JObject
                {
                    ["endpoint"] = path,
                    ["method"] = httpMethod,
                    ["description"] = $"{httpMethod} {path}",
                    ["source"] = "documentation"
                });
            }
        }

        return operations;
    }
}

// ── Discovery Engine ─────────────────────────────────────────────────────────

public class DiscoveryEngine
{
    private readonly MissionControlOptions _options;
    private readonly CapabilityIndex _index;
    private readonly McpChainClient _chainClient;
    private readonly ApiProxy _proxy;

    private static readonly Dictionary<string, CacheEntry> _describeCache =
        new Dictionary<string, CacheEntry>(StringComparer.OrdinalIgnoreCase);

    public DiscoveryEngine(MissionControlOptions options, CapabilityIndex index, ApiProxy proxy, McpChainClient chainClient = null)
    {
        _options = options;
        _index = index;
        _proxy = proxy;
        _chainClient = chainClient;
    }

    /// <summary>
    /// Discover capabilities based on query and discovery mode.
    /// Returns matching operations with optional schemas.
    /// </summary>
    public async Task<JObject> DiscoverAsync(
        ScriptBase context,
        string query,
        string domain = null,
        bool includeSchema = false)
    {
        switch (_options.DiscoveryMode)
        {
            case DiscoveryMode.Static:
                return DiscoverStatic(query, domain, includeSchema);

            case DiscoveryMode.Hybrid:
                return await DiscoverHybridAsync(context, query, domain, includeSchema).ConfigureAwait(false);

            case DiscoveryMode.McpChain:
                if (_chainClient == null)
                    return new JObject { ["success"] = false, ["error"] = "McpChainClient not configured" };
                return await _chainClient.DiscoverAsync(context, _options, query, domain).ConfigureAwait(false);

            default:
                return DiscoverStatic(query, domain, includeSchema);
        }
    }

    private JObject DiscoverStatic(string query, string domain, bool includeSchema)
    {
        if (_index == null)
            return new JObject { ["success"] = false, ["error"] = "No capability index configured" };

        var matches = _index.Search(query, domain, _options.MaxDiscoverResults);
        var operations = new JArray();

        foreach (var entry in matches)
        {
            var op = new JObject
            {
                ["cid"] = entry.Cid,
                ["endpoint"] = entry.Endpoint,
                ["method"] = entry.Method,
                ["outcome"] = entry.Outcome,
                ["domain"] = entry.Domain
            };

            if (entry.RequiredParams != null && entry.RequiredParams.Length > 0)
                op["requiredParams"] = new JArray(entry.RequiredParams);
            if (entry.OptionalParams != null && entry.OptionalParams.Length > 0)
                op["optionalParams"] = new JArray(entry.OptionalParams);

            if (includeSchema && !string.IsNullOrWhiteSpace(entry.SchemaJson))
            {
                try { op["inputSchema"] = JObject.Parse(entry.SchemaJson); }
                catch { op["inputSchema"] = entry.SchemaJson; }
            }

            operations.Add(op);
        }

        return new JObject
        {
            ["success"] = true,
            ["operationCount"] = operations.Count,
            ["totalCapabilities"] = _index.Count,
            ["operations"] = operations,
            ["cached"] = false
        };
    }

    private async Task<JObject> DiscoverHybridAsync(
        ScriptBase context, string query, string domain, bool includeSchema)
    {
        // Start with static index search
        var result = DiscoverStatic(query, domain, includeSchema);
        if (!result.Value<bool>("success")) return result;

        // If include_schema is requested and we have a describe endpoint pattern,
        // fetch live schemas for matched operations
        if (includeSchema && !string.IsNullOrWhiteSpace(_options.DescribeEndpointPattern))
        {
            var operations = result["operations"] as JArray;
            if (operations != null)
            {
                foreach (var op in operations)
                {
                    var endpoint = op.Value<string>("endpoint") ?? "";
                    var resource = ExtractResourceFromEndpoint(endpoint);
                    if (string.IsNullOrWhiteSpace(resource)) continue;

                    // Check describe cache
                    var describeCacheKey = $"describe:{resource}";
                    if (_describeCache.TryGetValue(describeCacheKey, out var cached) && cached.Expiry > DateTime.UtcNow)
                    {
                        op["liveSchema"] = cached.Result.DeepClone();
                        op["liveSchemaSource"] = "cache";
                        continue;
                    }

                    // Fetch live schema from describe endpoint
                    try
                    {
                        var describePath = _options.DescribeEndpointPattern.Replace("{resource}", resource);
                        var describeResult = await _proxy.InvokeAsync(context, describePath, "GET").ConfigureAwait(false);

                        if (describeResult.Value<bool?>("success") == true)
                        {
                            var describeData = describeResult["data"];
                            op["liveSchema"] = describeData;
                            op["liveSchemaSource"] = "live";

                            // Cache describe result
                            _describeCache[describeCacheKey] = new CacheEntry
                            {
                                Result = (describeData as JObject)?.DeepClone() as JObject ?? new JObject(),
                                Expiry = DateTime.UtcNow.AddMinutes(_options.DescribeCacheTTL)
                            };
                        }
                    }
                    catch { /* Describe failed, proceed with static schema only */ }
                }
            }
        }

        return result;
    }

    /// <summary>Extract resource name from an endpoint path (e.g., "/items/{id}" → "items").</summary>
    private static string ExtractResourceFromEndpoint(string endpoint)
    {
        if (string.IsNullOrWhiteSpace(endpoint)) return null;
        var segments = endpoint.Trim('/').Split('/');
        // Find the first non-parameter segment
        foreach (var seg in segments)
        {
            if (!seg.StartsWith("{") && !string.IsNullOrWhiteSpace(seg))
                return seg;
        }
        return null;
    }
}

// ── MissionControl (Registration) ────────────────────────────────────────────

public static class MissionControl
{
    /// <summary>
    /// Register scan, launch, and sequence tools on the MCP handler.
    /// This is the main entry point for mission control mode.
    /// </summary>
    public static void RegisterMission(
        McpRequestHandler handler,
        MissionControlOptions options,
        string capabilityIndexJson,
        ScriptBase context)
    {
        var index = !string.IsNullOrWhiteSpace(capabilityIndexJson)
            ? new CapabilityIndex(capabilityIndexJson)
            : null;

        var proxy = new ApiProxy(options);
        var chainClient = options.DiscoveryMode == DiscoveryMode.McpChain ? new McpChainClient() : null;
        var discovery = new DiscoveryEngine(options, index, proxy, chainClient);

        var serviceName = options.ServiceName ?? "api";

        // ── scan_{service} ────────────────────────────────────────────────

        var scanDescription = $"Scan for available {serviceName} operations matching your intent. " +
            $"Always call this before launch_{serviceName} to find the correct endpoint and required parameters. " +
            $"Returns operation summaries with endpoints, methods, and descriptions. " +
            $"Use include_schema=true to get full input parameter details for a specific operation.";

        handler.AddTool($"scan_{serviceName}", scanDescription,
            schema: s => s
                .String("query", "Natural language description of what you want to do (e.g., 'create a customer', 'list orders')", required: true)
                .String("domain", $"Filter by domain category (optional)", required: false)
                .Boolean("include_schema", "Set true to include full input parameter schemas in the results (costs more tokens)", required: false),
            handler: async (args, ct) =>
            {
                var query = args.Value<string>("query") ?? "";
                var domain = args.Value<string>("domain");
                var includeSchema = args.Value<bool?>("include_schema") ?? false;

                return await discovery.DiscoverAsync(context, query, domain, includeSchema).ConfigureAwait(false);
            },
            annotations: a => { a["readOnlyHint"] = true; a["idempotentHint"] = true; });

        // ── launch_{service} ─────────────────────────────────────────────

        var launchDescription = $"Launch a {serviceName} API operation. " +
            $"Use scan_{serviceName} first to find the correct endpoint. " +
            $"Replace any {{id}} placeholders in the endpoint with actual values.";

        handler.AddTool($"launch_{serviceName}", launchDescription,
            schema: s => s
                .String("endpoint", "API endpoint path (e.g., '/customers', '/orders/123')", required: true)
                .String("method", "HTTP method", required: true, enumValues: new[] { "GET", "POST", "PATCH", "PUT", "DELETE" })
                .Object("body", "Request body for POST/PATCH/PUT operations", nested => { }, required: false)
                .Object("query_params", "Query parameters as key-value pairs", nested => { }, required: false)
                .String("api_version", "API version override (optional)", required: false),
            handler: async (args, ct) =>
            {
                var endpoint = args.Value<string>("endpoint") ?? "";
                var method = args.Value<string>("method") ?? "GET";
                var body = args["body"] as JObject;
                var queryParams = args["query_params"] as JObject;
                var apiVersion = args.Value<string>("api_version");

                return await proxy.InvokeAsync(context, endpoint, method, body, queryParams, apiVersion, index).ConfigureAwait(false);
            });

        // ── sequence_{service} ───────────────────────────────────────────

        var batchDescription = $"Launch a sequence of multiple {serviceName} API operations in a single call. " +
            $"Maximum {options.MaxBatchSize} requests per sequence. " +
            $"Each request needs an id, endpoint, and method.";

        handler.AddTool($"sequence_{serviceName}", batchDescription,
            schema: s => s
                .Array("requests", "Array of API requests to execute",
                    itemSchema: new JObject
                    {
                        ["type"] = "object",
                        ["properties"] = new JObject
                        {
                            ["id"] = new JObject { ["type"] = "string", ["description"] = "Unique identifier for this request" },
                            ["endpoint"] = new JObject { ["type"] = "string", ["description"] = "API endpoint path" },
                            ["method"] = new JObject { ["type"] = "string", ["description"] = "HTTP method (GET, POST, PATCH, PUT, DELETE)" },
                            ["body"] = new JObject { ["type"] = "object", ["description"] = "Request body (for POST/PATCH/PUT)" },
                            ["query_params"] = new JObject { ["type"] = "object", ["description"] = "Query parameters" }
                        },
                        ["required"] = new JArray("endpoint", "method")
                    }, required: true)
                .String("api_version", "API version override (optional)", required: false),
            handler: async (args, ct) =>
            {
                var requests = args["requests"] as JArray;
                var apiVersion = args.Value<string>("api_version");

                return await proxy.BatchInvokeAsync(context, requests, apiVersion, index).ConfigureAwait(false);
            });
    }
}

// ── Error Handling ───────────────────────────────────────────────────────────

/// <summary>JSON-RPC 2.0 and MCP error codes.</summary>
public enum McpErrorCode
{
    // JSON-RPC 2.0.
    ParseError = -32700,
    InvalidRequest = -32600,
    MethodNotFound = -32601,
    InvalidParams = -32602,
    InternalError = -32603,

    // Legacy implementation-defined range (-32000 to -32019). 2026-07-28 forbids
    // allocating new codes here; this one predates the policy.
    RequestTimeout = -32000,

    // Reserved for the MCP specification (-32020 to -32099).
    HeaderMismatch = -32020,
    MissingRequiredClientCapability = -32021,
    UnsupportedProtocolVersion = -32022
}

public class McpException : Exception
{
    public McpErrorCode Code { get; }
    public McpException(McpErrorCode code, string message) : base(message) => Code = code;
}

// ── Schema Builder (Fluent API) ──────────────────────────────────────────────

/// <summary>
/// Fluent builder for the JSON Schema objects used in tool inputSchema and outputSchema.
///
/// Deliberately narrower than JSON Schema 2020-12 permits. Copilot Studio drops any tool
/// whose schema contains a reference type, and truncates schemas that use multi-type
/// arrays, so this builder never emits $ref, $defs, or "type": [...]. Nested objects are
/// inlined instead. If you hand-write a schema, keep to the same rules — and if you add
/// numeric bounds, note that Copilot Studio expects the draft-04 boolean form of
/// exclusiveMinimum, not the 2020-12 numeric form.
/// </summary>
public class McpSchemaBuilder
{
    private readonly JObject _properties = new JObject();
    private readonly JArray _required = new JArray();

    public McpSchemaBuilder String(string name, string description, bool required = false, string format = null, string[] enumValues = null)
    {
        var prop = new JObject { ["type"] = "string", ["description"] = description };
        if (format != null) prop["format"] = format;
        if (enumValues != null) prop["enum"] = new JArray(enumValues);
        _properties[name] = prop;
        if (required) _required.Add(name);
        return this;
    }

    public McpSchemaBuilder Integer(string name, string description, bool required = false, int? defaultValue = null)
    {
        var prop = new JObject { ["type"] = "integer", ["description"] = description };
        if (defaultValue.HasValue) prop["default"] = defaultValue.Value;
        _properties[name] = prop;
        if (required) _required.Add(name);
        return this;
    }

    public McpSchemaBuilder Number(string name, string description, bool required = false)
    {
        _properties[name] = new JObject { ["type"] = "number", ["description"] = description };
        if (required) _required.Add(name);
        return this;
    }

    public McpSchemaBuilder Boolean(string name, string description, bool required = false)
    {
        _properties[name] = new JObject { ["type"] = "boolean", ["description"] = description };
        if (required) _required.Add(name);
        return this;
    }

    public McpSchemaBuilder Array(string name, string description, JObject itemSchema, bool required = false)
    {
        _properties[name] = new JObject
        {
            ["type"] = "array",
            ["description"] = description,
            ["items"] = itemSchema
        };
        if (required) _required.Add(name);
        return this;
    }

    public McpSchemaBuilder Object(string name, string description, Action<McpSchemaBuilder> nestedConfig, bool required = false)
    {
        var nested = new McpSchemaBuilder();
        nestedConfig?.Invoke(nested);
        var obj = nested.Build();
        obj["description"] = description;
        _properties[name] = obj;
        if (required) _required.Add(name);
        return this;
    }

    public JObject Build()
    {
        var schema = new JObject { ["type"] = "object", ["properties"] = _properties };

        // Recommended empty-schema form for a tool that takes no parameters.
        if (_properties.Count == 0) schema["additionalProperties"] = false;
        if (_required.Count > 0) schema["required"] = _required;

        return schema;
    }
}

// ── Internal Registration Classes ────────────────────────────────────────────

internal class McpToolDefinition
{
    public string Name { get; set; }
    public string Title { get; set; }
    public string Description { get; set; }
    public JObject InputSchema { get; set; }
    public JObject OutputSchema { get; set; }
    public JObject Annotations { get; set; }
    public Func<JObject, CancellationToken, Task<object>> Handler { get; set; }
}

internal class McpResourceDefinition
{
    public string Uri { get; set; }
    public string Name { get; set; }
    public string Description { get; set; }
    public string MimeType { get; set; }
    public JObject Annotations { get; set; }
    public Func<CancellationToken, Task<JArray>> Handler { get; set; }
}

internal class McpResourceTemplateDefinition
{
    public string UriTemplate { get; set; }
    public string Name { get; set; }
    public string Description { get; set; }
    public string MimeType { get; set; }
    public JObject Annotations { get; set; }
    public Func<string, CancellationToken, Task<JArray>> Handler { get; set; }
}

public class McpPromptArgument
{
    public string Name { get; set; }
    public string Description { get; set; }
    public bool Required { get; set; }
}

internal class McpPromptDefinition
{
    public string Name { get; set; }
    public string Description { get; set; }
    public List<McpPromptArgument> Arguments { get; set; } = new List<McpPromptArgument>();
    public Func<JObject, CancellationToken, Task<JArray>> Handler { get; set; }
}

// ── McpRequestHandler ────────────────────────────────────────────────────────

public class McpRequestHandler
{
    private readonly McpServerOptions _options;

    // Dictionaries give O(1) dispatch. The parallel lists preserve registration order,
    // which 2026-07-28 asks for so clients can cache list results reliably.
    private readonly Dictionary<string, McpToolDefinition> _tools;
    private readonly List<McpToolDefinition> _toolOrder;
    private readonly Dictionary<string, McpResourceDefinition> _resources;
    private readonly List<McpResourceDefinition> _resourceOrder;
    private readonly List<McpResourceTemplateDefinition> _resourceTemplates;
    private readonly Dictionary<string, McpPromptDefinition> _prompts;
    private readonly List<McpPromptDefinition> _promptOrder;
    private readonly List<McpSkillDefinition> _skills;

    public Action<string, object> OnLog { get; set; }

    public McpRequestHandler(McpServerOptions options)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _tools = new Dictionary<string, McpToolDefinition>(StringComparer.OrdinalIgnoreCase);
        _toolOrder = new List<McpToolDefinition>();
        _resources = new Dictionary<string, McpResourceDefinition>(StringComparer.OrdinalIgnoreCase);
        _resourceOrder = new List<McpResourceDefinition>();
        _resourceTemplates = new List<McpResourceTemplateDefinition>();
        _prompts = new Dictionary<string, McpPromptDefinition>(StringComparer.OrdinalIgnoreCase);
        _promptOrder = new List<McpPromptDefinition>();
        _skills = new List<McpSkillDefinition>();
    }

    // ── Tool Registration ────────────────────────────────────────────────

    public McpRequestHandler AddTool(
        string name, string description,
        Action<McpSchemaBuilder> schema,
        Func<JObject, CancellationToken, Task<JObject>> handler,
        Action<JObject> annotations = null,
        string title = null,
        Action<McpSchemaBuilder> outputSchemaConfig = null)
    {
        var builder = new McpSchemaBuilder();
        schema?.Invoke(builder);

        JObject annotationsObject = null;
        if (annotations != null) { annotationsObject = new JObject(); annotations(annotationsObject); }

        JObject outputSchema = null;
        if (outputSchemaConfig != null) { var ob = new McpSchemaBuilder(); outputSchemaConfig(ob); outputSchema = ob.Build(); }

        var definition = new McpToolDefinition
        {
            Name = name,
            Title = title,
            Description = description,
            InputSchema = builder.Build(),
            OutputSchema = outputSchema,
            Annotations = annotationsObject,
            Handler = async (args, ct) => await handler(args, ct).ConfigureAwait(false)
        };

        McpToolDefinition previousTool;
        if (_tools.TryGetValue(name, out previousTool)) _toolOrder.Remove(previousTool);

        _tools[name] = definition;
        _toolOrder.Add(definition);
        return this;
    }

    // ── Resource Registration ─────────────────────────────────────────────

    public McpRequestHandler AddResource(
        string uri, string name, string description,
        Func<CancellationToken, Task<JArray>> handler,
        string mimeType = "application/json",
        Action<JObject> annotationsConfig = null)
    {
        JObject annotations = null;
        if (annotationsConfig != null) { annotations = new JObject(); annotationsConfig(annotations); }

        var definition = new McpResourceDefinition
        {
            Uri = uri, Name = name, Description = description,
            MimeType = mimeType, Annotations = annotations, Handler = handler
        };

        McpResourceDefinition previousResource;
        if (_resources.TryGetValue(uri, out previousResource)) _resourceOrder.Remove(previousResource);

        _resources[uri] = definition;
        _resourceOrder.Add(definition);
        return this;
    }

    public McpRequestHandler AddResourceTemplate(
        string uriTemplate, string name, string description,
        Func<string, CancellationToken, Task<JArray>> handler,
        string mimeType = "application/json",
        Action<JObject> annotationsConfig = null)
    {
        JObject annotations = null;
        if (annotationsConfig != null) { annotations = new JObject(); annotationsConfig(annotations); }

        _resourceTemplates.Add(new McpResourceTemplateDefinition
        {
            UriTemplate = uriTemplate, Name = name, Description = description,
            MimeType = mimeType, Annotations = annotations, Handler = handler
        });
        return this;
    }

    // ── Skill Registration ───────────────────────────────────────────────

    /// <summary>
    /// Publish an Agent Skill over MCP. The skill is exposed as ordinary MCP resources
    /// under the skill:// scheme, plus a generated skill://index.json discovery document
    /// that Agent Framework and Microsoft Foundry Toolbox read. Only the skill-md
    /// distribution type is produced.
    ///
    /// In mission control mode a skill is the natural place to document how the model
    /// should drive scan, launch, and sequence for a given business task.
    /// </summary>
    public McpRequestHandler AddSkill(
        string name,
        string description,
        string instructions,
        Action<McpSkillResourceBuilder> resources = null,
        string license = null,
        string compatibility = null,
        JObject metadata = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Skill name is required.");
        if (name.Length > 64)
            throw new ArgumentException($"Skill name '{name}' exceeds 64 characters.");
        if (!Regex.IsMatch(name, "^[a-z0-9]+(-[a-z0-9]+)*$"))
            throw new ArgumentException($"Skill name '{name}' must use lowercase letters, digits, and single hyphens, with no leading or trailing hyphen.");
        if (string.IsNullOrWhiteSpace(description))
            throw new ArgumentException($"Skill '{name}' requires a description.");
        if (description.Length > 1024)
            throw new ArgumentException($"Skill '{name}' description exceeds 1024 characters.");
        if (!string.IsNullOrEmpty(compatibility) && compatibility.Length > 500)
            throw new ArgumentException($"Skill '{name}' compatibility exceeds 500 characters.");

        var resourceBuilder = new McpSkillResourceBuilder();
        resources?.Invoke(resourceBuilder);

        var skill = new McpSkillDefinition
        {
            Name = name,
            Description = description,
            Instructions = instructions,
            License = license,
            Compatibility = compatibility,
            Metadata = metadata,
            Resources = resourceBuilder.Resources
        };

        _skills.RemoveAll(s => string.Equals(s.Name, name, StringComparison.OrdinalIgnoreCase));
        _skills.Add(skill);

        // The index handler runs at request time, so it always sees every skill
        // registered so far regardless of registration order.
        if (!_resources.ContainsKey(McpKeys.SkillIndexUri))
        {
            AddResource(McpKeys.SkillIndexUri, "Agent Skills index",
                "Discovery document listing the Agent Skills this server publishes.",
                handler: (ct) => Task.FromResult(BuildSkillIndexContents()));
        }

        AddResource(skill.SkillUri, name, description,
            handler: (ct) => Task.FromResult(new JArray
            {
                new JObject
                {
                    ["uri"] = skill.SkillUri,
                    ["mimeType"] = "text/markdown",
                    ["text"] = skill.RenderSkillMarkdown()
                }
            }),
            mimeType: "text/markdown");

        foreach (var resource in skill.Resources)
        {
            var uri = skill.ResourceUri(resource.Path);
            var captured = resource;

            AddResource(uri, resource.Path, resource.Description ?? resource.Path,
                handler: (ct) => Task.FromResult(new JArray
                {
                    new JObject
                    {
                        ["uri"] = uri,
                        ["mimeType"] = captured.MimeType,
                        ["text"] = captured.Content != null ? captured.Content() : string.Empty
                    }
                }),
                mimeType: resource.MimeType);
        }

        return this;
    }

    /// <summary>Build the skill://index.json contents from every registered skill.</summary>
    private JArray BuildSkillIndexContents()
    {
        var entries = new JArray();

        foreach (var skill in _skills)
        {
            var entry = new JObject
            {
                ["type"] = "skill-md",
                ["name"] = skill.Name,
                ["description"] = skill.Description,
                ["uri"] = skill.SkillUri
            };

            if (skill.Resources.Count > 0)
            {
                var resourceArray = new JArray();
                foreach (var resource in skill.Resources)
                {
                    resourceArray.Add(new JObject
                    {
                        ["path"] = resource.Path,
                        ["uri"] = skill.ResourceUri(resource.Path),
                        ["description"] = resource.Description,
                        ["mimeType"] = resource.MimeType
                    });
                }
                entry["resources"] = resourceArray;
            }

            entries.Add(entry);
        }

        return new JArray
        {
            new JObject
            {
                ["uri"] = McpKeys.SkillIndexUri,
                ["mimeType"] = "application/json",
                ["text"] = new JObject { ["skills"] = entries }.ToString(Newtonsoft.Json.Formatting.Indented)
            }
        };
    }

    // ── Prompt Registration ──────────────────────────────────────────────

    public McpRequestHandler AddPrompt(
        string name, string description,
        List<McpPromptArgument> arguments,
        Func<JObject, CancellationToken, Task<JArray>> handler)
    {
        var definition = new McpPromptDefinition
        {
            Name = name, Description = description,
            Arguments = arguments ?? new List<McpPromptArgument>(),
            Handler = handler
        };

        McpPromptDefinition previousPrompt;
        if (_prompts.TryGetValue(name, out previousPrompt)) _promptOrder.Remove(previousPrompt);

        _prompts[name] = definition;
        _promptOrder.Add(definition);
        return this;
    }

    // ── Main Handler ─────────────────────────────────────────────────────

    public Task<string> HandleAsync(string body, CancellationToken cancellationToken)
    {
        return HandleAsync(body, null, cancellationToken);
    }

    /// <summary>
    /// Process a request, using the Streamable HTTP headers to detect the protocol era
    /// and to check Mcp-Method / Mcp-Name against the body.
    /// </summary>
    public async Task<string> HandleAsync(string body, McpTransportHeaders headers, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(body))
            return SerializeError(null, McpErrorCode.InvalidRequest, "Empty request body");

        JObject request;
        try { request = JObject.Parse(body); }
        catch (JsonException) { return SerializeError(null, McpErrorCode.ParseError, "Invalid JSON"); }

        var ctx = BuildContext(request, headers);

        Log("McpRequestReceived", new
        {
            Method = ctx.Method,
            HasId = ctx.Id != null,
            Era = ctx.IsModern ? "modern" : "legacy",
            ProtocolVersion = ctx.ProtocolVersion
        });

        // 2026-07-28 negotiates per request rather than once per session.
        if (ctx.IsModern && !IsSupportedVersion(ctx.ProtocolVersion))
        {
            Log("McpUnsupportedProtocolVersion", new { Requested = ctx.ProtocolVersion });
            return SerializeError(ctx.Id, McpErrorCode.UnsupportedProtocolVersion,
                "Unsupported protocol version",
                new JObject
                {
                    ["supported"] = new JArray(_options.SupportedProtocolVersions),
                    ["requested"] = ctx.ProtocolVersion
                });
        }

        var headerError = ValidateHeaders(ctx, request, headers);
        if (headerError != null) return headerError;

        try
        {
            switch (ctx.Method)
            {
                // Discovery — servers MUST implement this in 2026-07-28.
                case "server/discover": return HandleDiscover(ctx);

                // The legacy handshake. A client that opens this way is asking for legacy
                // semantics even if it also sent a version marker, so this never 404s.
                case "initialize": return HandleInitialize(ctx, request);

                case "initialized":
                case "notifications/initialized":
                    return SerializeSuccess(ctx, new JObject());

                // Valid in both eras. Copilot Studio expects a JSON-RPC body for every
                // request including notifications, so this always answers.
                case "notifications/cancelled":
                    return SerializeSuccess(ctx, new JObject());

                // Removed in 2026-07-28: ping and logging/setLevel are gone, and resource
                // subscriptions moved to the subscriptions/listen stream, which a
                // request/response connector cannot hold open.
                case "notifications/roots/list_changed":
                case "ping":
                case "logging/setLevel":
                case "resources/subscribe":
                case "resources/unsubscribe":
                    return ctx.IsModern
                        ? MethodRemoved(ctx, ctx.Method)
                        : SerializeSuccess(ctx, new JObject());

                case "tools/list": return HandleToolsList(ctx);
                case "tools/call": return await HandleToolsCallAsync(ctx, request, cancellationToken).ConfigureAwait(false);

                case "resources/list": return HandleResourcesList(ctx);
                case "resources/templates/list": return HandleResourceTemplatesList(ctx);
                case "resources/read": return await HandleResourcesReadAsync(ctx, request, cancellationToken).ConfigureAwait(false);

                case "prompts/list": return HandlePromptsList(ctx);
                case "prompts/get": return await HandlePromptsGetAsync(ctx, request, cancellationToken).ConfigureAwait(false);

                case "completion/complete":
                    return SerializeSuccess(ctx, new JObject
                    {
                        ["completion"] = new JObject { ["values"] = new JArray(), ["total"] = 0, ["hasMore"] = false }
                    });

                default:
                    Log("McpMethodNotFound", new { Method = ctx.Method });
                    return SerializeError(ctx.Id, McpErrorCode.MethodNotFound, "Method not found", ctx.Method);
            }
        }
        catch (McpException ex) { return SerializeError(ctx.Id, ex.Code, ex.Message); }
        catch (Exception ex) { return SerializeError(ctx.Id, McpErrorCode.InternalError, ex.Message); }
    }

    // ── Era Detection ────────────────────────────────────────────────────

    /// <summary>
    /// Decide which protocol era this request belongs to and capture its metadata.
    ///
    /// The spec picks the era from how the client opens the conversation, so an
    /// initialize-style request is always legacy no matter what else it carries — a client
    /// mid-upgrade might send MCP-Protocol-Version while still using the handshake, and
    /// rejecting its initialize would break the connection for no benefit.
    ///
    /// Otherwise a request is modern when it carries a protocol version in _meta or in the
    /// MCP-Protocol-Version header, or when it calls server/discover. Everything else,
    /// Copilot Studio included, is served under legacy semantics.
    /// </summary>
    private McpRequestContext BuildContext(JObject request, McpTransportHeaders headers)
    {
        var paramsObj = request["params"] as JObject;
        var meta = paramsObj?["_meta"] as JObject;
        var method = request.Value<string>("method") ?? string.Empty;

        var metaVersion = meta?[McpKeys.ProtocolVersion]?.ToString();
        var version = !string.IsNullOrWhiteSpace(metaVersion) ? metaVersion : headers?.ProtocolVersion;

        var opensLegacy = method == "initialize"
            || method == "initialized"
            || method == "notifications/initialized";

        var isModern = !opensLegacy
            && (!string.IsNullOrWhiteSpace(version) || method == "server/discover");

        return new McpRequestContext
        {
            Id = request["id"],
            Method = method,
            IsModern = isModern,
            ProtocolVersion = !string.IsNullOrWhiteSpace(version) ? version : _options.ProtocolVersion,
            ClientInfo = meta?[McpKeys.ClientInfo] as JObject,
            ClientCapabilities = meta?[McpKeys.ClientCapabilities] as JObject,
            LogLevel = meta?[McpKeys.LogLevel]?.ToString(),
            InputResponses = paramsObj?["inputResponses"] as JObject,
            RequestState = paramsObj?["requestState"]?.ToString()
        };
    }

    private bool IsSupportedVersion(string version)
    {
        if (string.IsNullOrWhiteSpace(version)) return true;

        var supported = _options.SupportedProtocolVersions;
        if (supported == null || supported.Count == 0)
            return string.Equals(version, _options.ProtocolVersion, StringComparison.Ordinal);

        foreach (var candidate in supported)
            if (string.Equals(candidate, version, StringComparison.Ordinal)) return true;

        return false;
    }

    /// <summary>
    /// 2026-07-28 requires Mcp-Method and Mcp-Name on Streamable HTTP so gateways can route
    /// without parsing the body. A header that disagrees with the body is a HeaderMismatch.
    /// An absent header is ignored: the Power Platform gateway makes no guarantee that it
    /// forwards custom headers, and failing closed would break every deployment.
    /// </summary>
    private string ValidateHeaders(McpRequestContext ctx, JObject request, McpTransportHeaders headers)
    {
        if (!ctx.IsModern || !_options.ValidateRequestHeaders || headers == null) return null;

        if (!string.IsNullOrWhiteSpace(headers.Method) &&
            !string.Equals(headers.Method, ctx.Method, StringComparison.Ordinal))
        {
            Log("McpHeaderMismatch", new { Header = headers.Method, Body = ctx.Method });
            return SerializeError(ctx.Id, McpErrorCode.HeaderMismatch,
                "Mcp-Method header does not match the request method",
                new JObject { ["header"] = headers.Method, ["body"] = ctx.Method });
        }

        if (!string.IsNullOrWhiteSpace(headers.Name))
        {
            var bodyName = (request["params"] as JObject)?.Value<string>("name");
            if (!string.IsNullOrWhiteSpace(bodyName) &&
                !string.Equals(headers.Name, bodyName, StringComparison.Ordinal))
            {
                Log("McpHeaderMismatch", new { Header = headers.Name, Body = bodyName });
                return SerializeError(ctx.Id, McpErrorCode.HeaderMismatch,
                    "Mcp-Name header does not match the request target",
                    new JObject { ["header"] = headers.Name, ["body"] = bodyName });
            }
        }

        return null;
    }

    /// <summary>Report a method that 2026-07-28 removed, rather than a bare not-found.</summary>
    private string MethodRemoved(McpRequestContext ctx, string method)
    {
        Log("McpMethodRemoved", new { Method = method, ProtocolVersion = ctx.ProtocolVersion });
        return SerializeError(ctx.Id, McpErrorCode.MethodNotFound,
            $"'{method}' was removed in MCP 2026-07-28", method);
    }

    // ── Protocol Handlers ────────────────────────────────────────────────

    /// <summary>
    /// server/discover — mandatory in 2026-07-28. Reports supported versions,
    /// capabilities, and identity in a single round trip.
    /// </summary>
    private string HandleDiscover(McpRequestContext ctx)
    {
        var result = new JObject
        {
            ["supportedVersions"] = new JArray(_options.SupportedProtocolVersions),
            ["capabilities"] = BuildCapabilities(isModern: true)
        };

        if (!string.IsNullOrWhiteSpace(_options.Instructions))
            result["instructions"] = _options.Instructions;

        Log("McpDiscovered", new { Server = _options.ServerInfo.Name, Versions = _options.SupportedProtocolVersions.Count });
        return SerializeSuccess(ctx, result, McpCacheKind.Discover);
    }

    private JObject BuildCapabilities(bool isModern)
    {
        var capabilities = new JObject();

        if (_options.Capabilities.Tools) capabilities["tools"] = new JObject { ["listChanged"] = false };

        if (_options.Capabilities.Resources)
        {
            // subscribe is meaningless in the modern era without a subscriptions/listen stream.
            capabilities["resources"] = isModern
                ? new JObject { ["listChanged"] = false }
                : new JObject { ["subscribe"] = false, ["listChanged"] = false };
        }

        if (_options.Capabilities.Prompts) capabilities["prompts"] = new JObject { ["listChanged"] = false };
        if (_options.Capabilities.Completions) capabilities["completions"] = new JObject();

        // Logging is deprecated in 2026-07-28, so it is offered to legacy clients only.
        if (_options.Capabilities.Logging && !isModern) capabilities["logging"] = new JObject();

        if (_options.Capabilities.Extensions != null && _options.Capabilities.Extensions.Count > 0)
            capabilities["extensions"] = _options.Capabilities.Extensions;

        return capabilities;
    }

    private JObject BuildServerInfo(bool includeDetail)
    {
        var serverInfo = new JObject { ["name"] = _options.ServerInfo.Name, ["version"] = _options.ServerInfo.Version };
        if (!includeDetail) return serverInfo;

        if (!string.IsNullOrWhiteSpace(_options.ServerInfo.Title)) serverInfo["title"] = _options.ServerInfo.Title;
        if (!string.IsNullOrWhiteSpace(_options.ServerInfo.Description)) serverInfo["description"] = _options.ServerInfo.Description;
        if (_options.ServerInfo.Icons != null && _options.ServerInfo.Icons.Count > 0) serverInfo["icons"] = _options.ServerInfo.Icons;

        return serverInfo;
    }

    /// <summary>The legacy handshake, for clients on 2025-11-25 and earlier.</summary>
    private string HandleInitialize(McpRequestContext ctx, JObject request)
    {
        var clientProtocolVersion = request["params"]?["protocolVersion"]?.ToString();
        var negotiated = !string.IsNullOrWhiteSpace(clientProtocolVersion) ? clientProtocolVersion : "2025-11-25";

        var result = new JObject
        {
            ["protocolVersion"] = negotiated,
            ["capabilities"] = BuildCapabilities(isModern: false),
            ["serverInfo"] = BuildServerInfo(includeDetail: true)
        };

        if (!string.IsNullOrWhiteSpace(_options.Instructions)) result["instructions"] = _options.Instructions;

        Log("McpInitialized", new { Server = _options.ServerInfo.Name, Version = _options.ServerInfo.Version, ProtocolVersion = negotiated });
        return SerializeSuccess(ctx, result);
    }

    private string HandleToolsList(McpRequestContext ctx)
    {
        var toolsArray = new JArray();
        foreach (var tool in _toolOrder)
        {
            var toolObj = new JObject { ["name"] = tool.Name, ["description"] = tool.Description, ["inputSchema"] = tool.InputSchema };
            if (!string.IsNullOrWhiteSpace(tool.Title)) toolObj["title"] = tool.Title;
            if (tool.OutputSchema != null) toolObj["outputSchema"] = tool.OutputSchema;
            if (tool.Annotations != null && tool.Annotations.Count > 0) toolObj["annotations"] = tool.Annotations;
            toolsArray.Add(toolObj);
        }
        Log("McpToolsListed", new { Count = _toolOrder.Count });
        return SerializeSuccess(ctx, new JObject { ["tools"] = toolsArray }, McpCacheKind.List);
    }

    private string HandleResourcesList(McpRequestContext ctx)
    {
        var arr = new JArray();
        foreach (var r in _resourceOrder)
        {
            var o = new JObject { ["uri"] = r.Uri, ["name"] = r.Name };
            if (!string.IsNullOrWhiteSpace(r.Description)) o["description"] = r.Description;
            if (!string.IsNullOrWhiteSpace(r.MimeType)) o["mimeType"] = r.MimeType;
            if (r.Annotations != null && r.Annotations.Count > 0) o["annotations"] = r.Annotations;
            arr.Add(o);
        }
        Log("McpResourcesListed", new { Count = _resourceOrder.Count });
        return SerializeSuccess(ctx, new JObject { ["resources"] = arr }, McpCacheKind.List);
    }

    private string HandleResourceTemplatesList(McpRequestContext ctx)
    {
        var arr = new JArray();
        foreach (var t in _resourceTemplates)
        {
            var o = new JObject { ["uriTemplate"] = t.UriTemplate, ["name"] = t.Name };
            if (!string.IsNullOrWhiteSpace(t.Description)) o["description"] = t.Description;
            if (!string.IsNullOrWhiteSpace(t.MimeType)) o["mimeType"] = t.MimeType;
            if (t.Annotations != null && t.Annotations.Count > 0) o["annotations"] = t.Annotations;
            arr.Add(o);
        }
        Log("McpResourceTemplatesListed", new { Count = _resourceTemplates.Count });
        return SerializeSuccess(ctx, new JObject { ["resourceTemplates"] = arr }, McpCacheKind.List);
    }

    private async Task<string> HandleResourcesReadAsync(McpRequestContext ctx, JObject request, CancellationToken ct)
    {
        var uri = (request["params"] as JObject)?.Value<string>("uri");
        if (string.IsNullOrWhiteSpace(uri))
            return SerializeError(ctx.Id, McpErrorCode.InvalidParams, "Resource URI is required");

        if (_resources.TryGetValue(uri, out var resource))
        {
            try
            {
                var contents = await resource.Handler(ct).ConfigureAwait(false);
                Log("McpResourceReadCompleted", new { Uri = uri });
                return SerializeSuccess(ctx, new JObject { ["contents"] = contents }, McpCacheKind.Resource);
            }
            catch (Exception ex)
            {
                Log("McpResourceReadError", new { Uri = uri, Error = ex.Message });
                return SerializeError(ctx.Id, McpErrorCode.InternalError, ex.Message);
            }
        }

        foreach (var tmpl in _resourceTemplates)
        {
            if (MatchesUriTemplate(tmpl.UriTemplate, uri))
            {
                try
                {
                    var contents = await tmpl.Handler(uri, ct).ConfigureAwait(false);
                    Log("McpResourceReadCompleted", new { Uri = uri });
                    return SerializeSuccess(ctx, new JObject { ["contents"] = contents }, McpCacheKind.Resource);
                }
                catch (Exception ex)
                {
                    Log("McpResourceReadError", new { Uri = uri, Error = ex.Message });
                    return SerializeError(ctx.Id, McpErrorCode.InternalError, ex.Message);
                }
            }
        }

        // 2026-07-28 moved resource-not-found from -32002 to -32602 (Invalid Params).
        return SerializeError(ctx.Id, McpErrorCode.InvalidParams, $"Resource not found: {uri}");
    }

    private static bool MatchesUriTemplate(string template, string uri)
    {
        var tp = template.Split('/');
        var up = uri.Split('/');
        if (tp.Length != up.Length) return false;
        for (int i = 0; i < tp.Length; i++)
        {
            if (tp[i].StartsWith("{") && tp[i].EndsWith("}")) continue;
            if (!string.Equals(tp[i], up[i], StringComparison.OrdinalIgnoreCase)) return false;
        }
        return true;
    }

    public static Dictionary<string, string> ExtractUriParameters(string template, string uri)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var tp = template.Split('/');
        var up = uri.Split('/');
        if (tp.Length != up.Length) return result;
        for (int i = 0; i < tp.Length; i++)
        {
            if (tp[i].StartsWith("{") && tp[i].EndsWith("}"))
                result[tp[i].Substring(1, tp[i].Length - 2)] = up[i];
        }
        return result;
    }

    private string HandlePromptsList(McpRequestContext ctx)
    {
        var arr = new JArray();
        foreach (var p in _promptOrder)
        {
            var o = new JObject { ["name"] = p.Name };
            if (!string.IsNullOrWhiteSpace(p.Description)) o["description"] = p.Description;
            if (p.Arguments.Count > 0)
            {
                var args = new JArray();
                foreach (var a in p.Arguments)
                {
                    var ao = new JObject { ["name"] = a.Name };
                    if (!string.IsNullOrWhiteSpace(a.Description)) ao["description"] = a.Description;
                    if (a.Required) ao["required"] = true;
                    args.Add(ao);
                }
                o["arguments"] = args;
            }
            arr.Add(o);
        }
        Log("McpPromptsListed", new { Count = _promptOrder.Count });
        return SerializeSuccess(ctx, new JObject { ["prompts"] = arr }, McpCacheKind.List);
    }

    private async Task<string> HandlePromptsGetAsync(McpRequestContext ctx, JObject request, CancellationToken ct)
    {
        var paramsObj = request["params"] as JObject;
        var name = paramsObj?.Value<string>("name");
        var arguments = paramsObj?["arguments"] as JObject ?? new JObject();

        if (string.IsNullOrWhiteSpace(name))
            return SerializeError(ctx.Id, McpErrorCode.InvalidParams, "Prompt name is required");
        if (!_prompts.TryGetValue(name, out var prompt))
            return SerializeError(ctx.Id, McpErrorCode.InvalidParams, $"Prompt not found: {name}");

        try
        {
            var messages = await prompt.Handler(arguments, ct).ConfigureAwait(false);
            var result = new JObject { ["messages"] = messages };
            if (!string.IsNullOrWhiteSpace(prompt.Description)) result["description"] = prompt.Description;
            return SerializeSuccess(ctx, result);
        }
        catch (Exception ex) { return SerializeError(ctx.Id, McpErrorCode.InternalError, ex.Message); }
    }

    private async Task<string> HandleToolsCallAsync(McpRequestContext ctx, JObject request, CancellationToken ct)
    {
        var paramsObj = request["params"] as JObject;
        var toolName = paramsObj?.Value<string>("name");
        var arguments = paramsObj?["arguments"] as JObject ?? new JObject();

        if (string.IsNullOrWhiteSpace(toolName))
            return SerializeError(ctx.Id, McpErrorCode.InvalidParams, "Tool name is required");
        if (!_tools.TryGetValue(toolName, out var tool))
            return SerializeError(ctx.Id, McpErrorCode.InvalidParams, $"Unknown tool: {toolName}");

        Log("McpToolCallStarted", new { Tool = toolName, IsRetry = ctx.InputResponses != null });

        try
        {
            var result = await tool.Handler(arguments, ct).ConfigureAwait(false);

            // Multi round-trip request: the tool needs more input before it can finish.
            if (result is JObject marker && marker.Value<bool?>("__mcpInputRequired") == true)
                return SerializeInputRequired(ctx, toolName, marker);

            JObject callResult;
            if (result is JObject jobj && jobj["content"] is JArray contentArray
                && contentArray.Count > 0 && contentArray[0]?["type"] != null)
            {
                callResult = new JObject { ["content"] = contentArray, ["isError"] = jobj.Value<bool?>("isError") ?? false };

                // structuredContent may be any JSON value as of 2026-07-28.
                if (jobj["structuredContent"] != null) callResult["structuredContent"] = jobj["structuredContent"];
            }
            else
            {
                string text;
                if (result is JObject po) text = po.ToString(Newtonsoft.Json.Formatting.Indented);
                else if (result is string s) text = s;
                else text = result == null ? "{}" : JsonConvert.SerializeObject(result, Newtonsoft.Json.Formatting.Indented);

                callResult = new JObject
                {
                    ["content"] = new JArray { new JObject { ["type"] = "text", ["text"] = text } },
                    ["isError"] = false
                };
            }

            Log("McpToolCallCompleted", new { Tool = toolName });
            return SerializeSuccess(ctx, callResult);
        }
        catch (ArgumentException ex)
        {
            return SerializeSuccess(ctx, new JObject
            { ["content"] = new JArray { new JObject { ["type"] = "text", ["text"] = $"Invalid arguments: {ex.Message}" } }, ["isError"] = true });
        }
        catch (McpException ex)
        {
            return SerializeSuccess(ctx, new JObject
            { ["content"] = new JArray { new JObject { ["type"] = "text", ["text"] = $"Tool error: {ex.Message}" } }, ["isError"] = true });
        }
        catch (Exception ex)
        {
            Log("McpToolCallError", new { Tool = toolName, Error = ex.Message });
            return SerializeSuccess(ctx, new JObject
            { ["content"] = new JArray { new JObject { ["type"] = "text", ["text"] = $"Tool execution failed: {ex.Message}" } }, ["isError"] = true });
        }
    }

    /// <summary>
    /// Emit an input_required result. Legacy clients cannot interpret resultType, so they
    /// receive a tool error naming what the tool still needs rather than a silent failure.
    /// </summary>
    private string SerializeInputRequired(McpRequestContext ctx, string toolName, JObject marker)
    {
        var inputRequests = marker["inputRequests"] as JObject ?? new JObject();

        if (!ctx.IsModern)
        {
            var needed = string.Join(", ", inputRequests.Properties().Select(p => p.Name));
            Log("McpInputRequiredUnsupported", new { Tool = toolName, Needed = needed });

            return SerializeSuccess(ctx, new JObject
            {
                ["content"] = new JArray
                {
                    TextContent($"'{toolName}' needs additional input ({needed}). That requires an MCP client on 2026-07-28 or later; supply the values as tool arguments instead.")
                },
                ["isError"] = true
            });
        }

        var result = new JObject { ["inputRequests"] = inputRequests };

        var requestState = marker.Value<string>("requestState");
        if (!string.IsNullOrWhiteSpace(requestState)) result["requestState"] = requestState;

        Log("McpInputRequired", new { Tool = toolName, Count = inputRequests.Count });
        return SerializeSuccess(ctx, result, McpCacheKind.None, "input_required");
    }

    // ── Content Helpers ──────────────────────────────────────────────────

    public static JObject TextContent(string text) => new JObject { ["type"] = "text", ["text"] = text };
    public static JObject ImageContent(string base64Data, string mimeType) => new JObject { ["type"] = "image", ["data"] = base64Data, ["mimeType"] = mimeType };
    public static JObject AudioContent(string base64Data, string mimeType) => new JObject { ["type"] = "audio", ["data"] = base64Data, ["mimeType"] = mimeType };
    public static JObject ResourceContent(string uri, string text, string mimeType = "text/plain") =>
        new JObject { ["type"] = "resource", ["resource"] = new JObject { ["uri"] = uri, ["text"] = text, ["mimeType"] = mimeType } };

    /// <summary>
    /// Create a resource link. Points the client at a resource it can fetch itself,
    /// instead of embedding the bytes in the tool result.
    /// </summary>
    public static JObject ResourceLinkContent(string uri, string name, string description = null, string mimeType = null)
    {
        var link = new JObject { ["type"] = "resource_link", ["uri"] = uri, ["name"] = name };
        if (!string.IsNullOrWhiteSpace(description)) link["description"] = description;
        if (!string.IsNullOrWhiteSpace(mimeType)) link["mimeType"] = mimeType;
        return link;
    }

    public static JObject ToolResult(JArray content, JToken structuredContent = null, bool isError = false)
    {
        var result = new JObject { ["content"] = content, ["isError"] = isError };
        if (structuredContent != null) result["structuredContent"] = structuredContent;
        return result;
    }

    // ── Multi Round-Trip Requests ────────────────────────────────────────

    /// <summary>
    /// Ask the client for more input before the tool can finish. Return this from a tool
    /// handler; the client answers by retrying the same tools/call with inputResponses
    /// attached, which arrive on McpRequestContext.InputResponses.
    ///
    /// This is how a stateless server performs elicitation as of 2026-07-28. Because the
    /// server holds no state between the two calls, encode anything you need to resume in
    /// requestState and read it back off the retry. In mission control mode this is the
    /// natural way to confirm a destructive launch before it executes.
    /// </summary>
    public static JObject InputRequired(JObject inputRequests, string requestState = null)
    {
        var result = new JObject
        {
            ["__mcpInputRequired"] = true,
            ["inputRequests"] = inputRequests ?? new JObject()
        };
        if (!string.IsNullOrWhiteSpace(requestState)) result["requestState"] = requestState;
        return result;
    }

    /// <summary>Build a single elicitation entry for an InputRequired result.</summary>
    public static JObject ElicitationRequest(string message, Action<McpSchemaBuilder> schemaConfig, string mode = "form")
    {
        var builder = new McpSchemaBuilder();
        schemaConfig?.Invoke(builder);

        return new JObject
        {
            ["method"] = "elicitation/create",
            ["params"] = new JObject
            {
                ["mode"] = mode,
                ["message"] = message,
                ["requestedSchema"] = builder.Build()
            }
        };
    }

    // ── JSON-RPC Serialization ───────────────────────────────────────────

    private string SerializeSuccess(McpRequestContext ctx, JObject result) =>
        SerializeSuccess(ctx, result, McpCacheKind.None, "complete");

    private string SerializeSuccess(McpRequestContext ctx, JObject result, McpCacheKind cache) =>
        SerializeSuccess(ctx, result, cache, "complete");

    /// <summary>
    /// Envelope a successful result. Modern callers additionally get resultType, server
    /// identity in _meta, and cache hints. Legacy callers get exactly the shape they got
    /// before 2026-07-28, which is what keeps Copilot Studio working unchanged.
    /// </summary>
    private string SerializeSuccess(McpRequestContext ctx, JObject result, McpCacheKind cache, string resultType)
    {
        result = result ?? new JObject();

        if (ctx != null && ctx.IsModern)
        {
            result["resultType"] = resultType;

            var meta = result["_meta"] as JObject ?? new JObject();
            meta[McpKeys.ServerInfo] = BuildServerInfo(includeDetail: false);
            result["_meta"] = meta;

            // Only complete results are cacheable; input_required is interim.
            if (resultType == "complete") ApplyCacheHints(result, cache);
        }

        return new JObject { ["jsonrpc"] = "2.0", ["id"] = ctx?.Id, ["result"] = result }
            .ToString(Newtonsoft.Json.Formatting.None);
    }

    private void ApplyCacheHints(JObject result, McpCacheKind cache)
    {
        switch (cache)
        {
            case McpCacheKind.List:
                result["ttlMs"] = Math.Max(0, _options.ListCacheTtlMs);
                result["cacheScope"] = _options.ListCacheScope ?? "public";
                break;

            case McpCacheKind.Resource:
                result["ttlMs"] = Math.Max(0, _options.ResourceCacheTtlMs);
                result["cacheScope"] = _options.ResourceCacheScope ?? "private";
                break;

            case McpCacheKind.Discover:
                result["ttlMs"] = Math.Max(0, _options.DiscoverCacheTtlMs);
                result["cacheScope"] = _options.ListCacheScope ?? "public";
                break;
        }
    }

    private string SerializeError(JToken id, McpErrorCode code, string message, JToken data = null)
    {
        var error = new JObject { ["code"] = (int)code, ["message"] = message };
        if (data != null && data.Type != JTokenType.Null) error["data"] = data;
        return new JObject { ["jsonrpc"] = "2.0", ["id"] = id, ["error"] = error }.ToString(Newtonsoft.Json.Formatting.None);
    }

    private void Log(string eventName, object data) => OnLog?.Invoke(eventName, data);
}

/// <summary>Which cache hints a result should carry, per the 2026-07-28 CacheableResult rules.</summary>
public enum McpCacheKind
{
    None,
    List,
    Resource,
    Discover
}
