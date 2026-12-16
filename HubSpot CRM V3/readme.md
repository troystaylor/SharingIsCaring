# HubSpot CRM V3

Work with HubSpot CRM objects (contacts, companies, deals, tickets, products, line items, quotes, discounts, fees, taxes, goal targets and feedback submissions), records of any other type including custom objects, associations, lists, imports, exports, owners, properties, pipelines and custom object schemas, using the HubSpot 2026-09 API.

This is a dual-purpose connector. One deployment gives you:

- **Standard operations** for Power Automate, Power Apps and Logic Apps.
- **An MCP endpoint** (`Invoke HubSpot CRM MCP`) for Copilot Studio, with three tools that reach every HubSpot CRM operation: `scan_hubspot_crm`, `launch_hubspot_crm` and `sequence_hubspot_crm`.

## Publisher: Troy Taylor

## What is new in V3

- **Two ways to authenticate.** Choose **OAuth 2.0** or **Access token** when you create a connection. Use OAuth when people sign in as themselves. Use an access token for a single account or an automated service.
- **No `Bearer` prefix needed.** Paste the token on its own. A token that already starts with `Bearer` also works.
- **HubSpot 2026-09 OAuth endpoints.** The OAuth connection uses HubSpot's [2026-09 token endpoint](https://developers.hubspot.com/docs/api-reference/latest/authentication/manage-oauth-tokens), which takes the client secret and refresh token in the request body. HubSpot deprecates v1 of the OAuth API on February 16, 2027.
- **MCP endpoint** for Copilot Studio agents.
- **HubSpot 2026-09 API.** Every operation calls a dated `2026-09` endpoint, such as `/crm/objects/2026-09/contacts`, and is generated from HubSpot's published API definitions.
- **New areas.** Properties, pipelines and custom object schemas are new in V3. The record operations work with any object type, including custom objects, leads and orders.
- **Where other objects are.** Calls, emails, meetings, notes and tasks are in the HubSpot Engagements V3 connector.
- **Documented operations only.** Every operation matches an endpoint on HubSpot's 2026-09 API reference, apart from two custom object schema association operations that V2 had and HubSpot's API definition still lists. Merge is included for contacts, companies, deals and tickets, and permanent (GDPR) delete for contacts, because those are the objects HubSpot documents them for. Feedback submissions are read-only.
- **More CRM areas.** Limits, object tags, pipeline rules and approvals, property validation rules, recurring tasks, deal splits, forecast types, the object library, and calling and video conferencing extension settings.

## Prerequisites

- A [HubSpot](https://www.hubspot.com) account. To create an access token or an OAuth app you need Super Admin access, or a user with access to **Development**.
- A Power Platform environment where you can create custom connectors, and Python with `pip`, to install the Power Platform Connectors CLI (`paconn`). For an OAuth-only deployment you can use the Power Platform CLI (`pac`) instead.
- A HubSpot subscription that includes the features you call. Some operations need a Professional or Enterprise hub.

## Deploy the connector

Deploy with the Power Platform Connectors CLI (`paconn`) to offer both OAuth and an access token. The `pac connector create` command doesn't keep that choice, so a connector deployed with it directly would have neither option. If you only want OAuth, see [OAuth only, with `pac`](#oauth-only-with-pac).

1. Install the CLI and sign in:

   ```powershell
   pip install paconn
   paconn login
   ```

2. If you will use OAuth, open `apiProperties.json` and replace `[YOUR_CLIENT_ID]` with the client ID of your HubSpot app. Leave it as it is if you will only use access tokens.

3. Use the minified API definition. The formatted `apiDefinition.swagger.json` is about 1.5 million characters, and Power Platform accepts at most 1,000,000 characters in a connector definition, so this folder includes `apiDefinition.min.json`, the same definition without whitespace. If you change `apiDefinition.swagger.json`, regenerate the minified file with PowerShell 7:

   ```powershell
   Get-Content apiDefinition.swagger.json -Raw | ConvertFrom-Json -Depth 100 | ConvertTo-Json -Depth 100 -Compress | Set-Content apiDefinition.min.json -Encoding utf8NoBOM
   ```

4. Create the connector from this folder:

   ```powershell
   paconn create --env <YOUR_ENVIRONMENT_ID> `
       --api-def apiDefinition.min.json `
       --api-prop apiProperties.json `
       --script script.csx `
       --secret <YOUR_CLIENT_SECRET>
   ```

   `paconn` requires `--secret` because the connector supports OAuth. If you will only use access tokens, pass any value. `paconn` also writes a `settings.json` file with your environment and connector IDs.

5. Choose how you will authenticate, then follow the matching section below.

### OAuth only, with `pac`

If you only want OAuth, you can deploy with the Power Platform CLI (`pac`) instead. `pac` can't create the choice between OAuth and an access token, so give it a copy of `apiProperties.json` that has OAuth as the only connection type. Connections to the connector then use OAuth only.

1. Create the OAuth-only copy:

   ```powershell
   $p = Get-Content apiProperties.json -Raw | ConvertFrom-Json
   $oauth = $p.properties.connectionParameterSets.values | Where-Object name -eq 'oauth2'
   $p.properties | Add-Member -NotePropertyName connectionParameters -NotePropertyValue $oauth.parameters
   $p.properties.PSObject.Properties.Remove('connectionParameterSets')
   $p | ConvertTo-Json -Depth 20 | Set-Content apiProperties.oauth.json -Encoding utf8
   ```

2. In `apiProperties.oauth.json`, replace `[YOUR_CLIENT_ID]` with the client ID of your HubSpot app.

3. Use the minified API definition, `apiDefinition.min.json`, as described in [Deploy the connector](#deploy-the-connector). `pac` also rejects a definition over 1,000,000 characters.

4. Sign in and create the connector:

   ```powershell
   pac auth create --environment <YOUR_ENVIRONMENT_ID>
   pac connector create --environment <YOUR_ENVIRONMENT_ID> `
       --api-definition-file apiDefinition.min.json `
       --api-properties-file apiProperties.oauth.json `
       --script-file script.csx
   ```

   You don't pass the client secret here. You enter the client ID and client secret when you create a connection.

## Option 1: Access token

Use a token when one HubSpot account and one set of permissions is enough.

1. Create the token in HubSpot. Any of these work:
   - A **static auth app** built on the HubSpot developer platform (`distribution: private`, `auth.type: static`). Copy the token from the app settings.
   - A **service key**.
   - A **legacy private app**: **Settings > Integrations > Private Apps**, then **Auth > Show token**.
2. Give the token only the scopes you need. See [Scopes](#scopes).
3. In Power Automate, Power Apps or Copilot Studio, create a connection to this connector, choose **Access token**, and paste the token.

## Option 2: OAuth 2.0

Use OAuth when each person should sign in to HubSpot with their own account, or when you want HubSpot to manage token refresh.

1. In the Power Platform maker portal, open the connector, then **Edit > Security**. Choose **OAuth 2.0** and note the **Redirect URL** that the platform generated for your connector. It is unique to your connector and environment.
2. In HubSpot, create an app configured for OAuth and add that redirect URL. Add the scopes your operations need to the app's required scopes. See [Scopes](#scopes).
3. Copy the app's **Client ID** and **Client secret**.
4. Create a connection, choose **OAuth 2.0**, enter the client ID and client secret, and sign in to HubSpot.

The connector uses these endpoints:

| Setting | Value |
| --- | --- |
| Authorization URL | `https://app.hubspot.com/oauth/authorize` |
| Token URL | `https://api.hubapi.com/oauth/2026-09/token` |
| Refresh URL | `https://api.hubapi.com/oauth/2026-09/token` |
| Scope | Leave empty. HubSpot takes the scopes from your app. |

## Scopes

HubSpot takes OAuth scopes from your app, so the connector doesn't request any and the token request doesn't send any. Add the `oauth` scope and the scopes for the areas you use to your app's required scopes. For an access token, grant the token the same scopes. These names come from the scope lists in HubSpot's published 2026-09 API definitions.

| Area | Read operations | Write operations |
| --- | --- | --- |
| Companies | `crm.objects.companies.read` | `crm.objects.companies.write` |
| Contacts | `crm.objects.contacts.read` | `crm.objects.contacts.write` |
| Deals | `crm.objects.deals.read` | `crm.objects.deals.write` |
| Tickets | `crm.objects.tickets.read` | `crm.objects.tickets.write` |
| Products | `crm.objects.products.read` | `crm.objects.products.write` |
| Line items | `crm.objects.line_items.read` | `crm.objects.line_items.write` |
| Quotes | `crm.objects.quotes.read` | `crm.objects.quotes.write` |
| Discounts, fees and taxes | `e-commerce` | `e-commerce` |
| Goal targets | `crm.objects.goals.read` | `crm.objects.goals.write` |
| Feedback submissions | `crm.objects.feedback_submissions.read` | HubSpot lists only the read scope for these operations |
| Records of other types, including custom objects | `crm.objects.custom.read` | `crm.objects.custom.write` |
| Associations | The read scope of both object types | The write scope of both object types |
| Lists | `crm.lists.read` | `crm.lists.write` |
| Imports | `crm.import` | `crm.import` |
| Exports | `crm.export` | `crm.export` |
| Owners | `crm.objects.owners.read` | Not applicable |
| Properties and pipelines | The read scope of the object type | `crm.schemas.<object>.write`, for example `crm.schemas.contacts.write` |
| Custom object schemas | `crm.schemas.custom.read` | `crm.schemas.custom.write` |
| App CRM cards | Not applicable | Not applicable. These operations take a developer API key in the `hapikey` parameter. |
| Limits | `crm.objects.custom.read` | Not applicable |
| Object library | The read scope of the object type you check | Not applicable |
| Object tags | `crm.object_tags.read` | HubSpot lists only the read scope for these operations |
| Pipeline rules and approvals | `crm.pipelines.governance.read` | `crm.pipelines.governance.write` |
| Property validation rules | `e-commerce` | `e-commerce` |
| Recurring tasks | The read scope of the object the task is on, for example `crm.objects.contacts.read` | The matching write scope, for example `crm.objects.contacts.write` |
| Deal splits | `crm.objects.deal_splits.read` | `crm.objects.deal_splits.write` |
| Forecast types | `crm.objects.forecasts.read` | Not applicable |
| Calling extension transcripts and recordings | Not applicable | `crm.objects.contacts.write` and `crm.schemas.contacts.write` |
| Calling extension and video conferencing settings | Not applicable | Not applicable. These operations take a developer API key in the `hapikey` parameter. |

HubSpot accepts more than one scope for most operations, including scopes for sensitive data. What you can do also depends on your HubSpot subscription and the user's permissions.

## Use with Copilot Studio

1. In your agent, choose **Add a tool** and select this connector's **Invoke HubSpot CRM MCP** operation.
2. Create the connection with either authentication option.
3. Ask the agent a question. It calls `scan_hubspot_crm` to find the right operation, then `launch_hubspot_crm` to run it. Use `sequence_hubspot_crm` to run several calls in one step.

| Tool | Purpose |
| --- | --- |
| `scan_hubspot_crm` | Find operations by intent, with optional input schemas. |
| `launch_hubspot_crm` | Call one HubSpot endpoint with a method, optional `body` and optional `query_params`. |
| `sequence_hubspot_crm` | Run up to 20 calls in order. |

Paged results return `nextAfter`. Pass it back as `query_params.after` to get the next page.

## Supported operations

This connector has 295 operations.


### Companies

| Operation | Description |
| --- | --- |
| List companies | Retrieve all companies, using query parameters to control the information that gets returned. |
| Create company | Create a single company. Include a properties object to define property values for the company, along with an associations array to define associations with… |
| Batch archive companies | Delete a batch of companies by ID. Deleted companies can be restored within 90 days of deletion. Learn more about restoring records. |
| Batch create companies | Create a batch of companies. The inputs array can contain a properties object to define property values for each company, along with an associations array to… |
| Batch read companies | Retrieve a batch of companies by ID (companyId) or by a unique property (idProperty). You can specify what is returned using the properties query parameter. |
| Batch update companies | Update a batch of companies by ID. |
| Batch upsert companies | Create or update companies identified by a unique property value as specified by the idProperty query parameter. |
| Merge companies | Merge two company records. Learn more about merging records. |
| Search companies | Search for companies by filtering on properties, searching through associations, and sorting results. Learn more about CRM search. |
| Get company | Retrieve a company by its ID (companyId) or by a unique property (idProperty). You can specify what is returned using the properties query parameter. |
| Update company | Update a company by ID (companyId) or unique property value (idProperty). Provided property values will be overwritten. |
| Archive company | Delete a company by ID. Deleted companies can be restored within 90 days of deletion. Learn more about restoring records. |

### Contacts

| Operation | Description |
| --- | --- |
| List contacts | Retrieve all contacts, using query parameters to specify the information that gets returned. |
| Create contact | Create a single contact. Include a properties object to define property values for the contact, along with an associations array to define associations with… |
| Batch archive contacts | Archive a batch of contacts by ID. Archived contacts can be restored within 90 days of deletion. |
| Batch create contacts | Create a batch of contacts. The inputs array can contain a properties object to define property values for each record, along with an associations array to… |
| Batch read contacts | Retrieve a batch of contacts by ID (contactId) or unique property value (idProperty). |
| Batch update contacts | Update a batch of contacts by ID (contactId) or unique property value (idProperty). Provided property values will be overwritten. |
| Batch upsert contacts | Upsert a batch of contacts. The inputs array can contain a properties object to define property values for each record. |
| Delete contact permanently (GDPR) | Permanently delete a contact and all associated content to follow GDPR. Use optional property idProperty set to email to identify contact by email address. |
| Merge contacts | Merge two contact records. Learn more about merging records. |
| Search contacts | Search for contacts by filtering on properties, searching through associations, and sorting results. Learn more about CRM search. |
| Get contact | Retrieve a contact by its ID (contactId) or by a unique property (idProperty). You can specify what is returned using the properties query parameter. |
| Update contact | Update an existing contact, identified by ID or email/unique property value. To identify a contact by ID, include the ID in the request URL path. |
| Archive contact | Delete a contact by ID. Deleted contacts can be restored within 90 days of deletion. |

### Deals

| Operation | Description |
| --- | --- |
| List deals | Read a page of deals. Control what is returned via the properties query param. |
| Create deal | Create a deal with the given properties and return a copy of the object, including the ID. Documentation and examples for creating standard deals is provided. |
| Batch archive deals | Archive multiple deals using their IDs. |
| Batch create deals | Create multiple deals in a single request. |
| Batch read deals | Retrieve records by record ID or include the idProperty parameter to retrieve records by a custom unique value property. |
| Batch update deals | Update multiple deals using their internal IDs or unique property values. |
| Batch upsert deals | Create or update records identified by a unique property value as specified by the idProperty query param. |
| Merge deals | Combine two deals of the same type into a single deal. |
| Search deals | Search for deals using specified criteria and filters. |
| Get deal | Read an Object identified by {dealId}. {dealId} refers to the internal object ID by default, or optionally any unique property value as specified by the… |
| Update deal | Perform a partial update of an Object identified by {dealId}or optionally a unique property value as specified by the idProperty query param. |
| Archive deal | Move an Object identified by {dealId} to the recycling bin. |

### Discounts

| Operation | Description |
| --- | --- |
| List discounts | Read a page of objects of a specified type in your HubSpot account. |
| Create discount | Create a CRM object with the specified properties and receive a copy of the object, including its ID. |
| Batch archive discounts | Archive a batch of CRM objects identified by their IDs. This operation moves the specified objects to the archive, effectively removing them from active use… |
| Batch create discounts | Create a batch of CRM objects with specified properties in your HubSpot account. |
| Batch read discounts | Retrieve a batch of CRM objects by their internal IDs or unique property values. |
| Batch update discounts | Update a batch of CRM objects by specifying their properties. This endpoint allows you to perform bulk updates on objects of a specified type, which can be… |
| Batch upsert discounts | Create or update a batch of CRM objects by their unique property values. |
| Search discounts | Search for CRM objects of a specified type using various filters and criteria. |
| Get discount | Read an Object identified by {objectId}. {objectId} refers to the internal object ID by default, or optionally any unique property value as specified by the… |
| Update discount | Perform a partial update of an Object identified by {objectId}. {objectId} refers to the internal object ID by default, or optionally any unique property value… |
| Archive discount | Move an object identified by {objectId} to the recycling bin. This operation allows you to archive an object of a specified type, effectively removing it from… |

### Feedback submissions

| Operation | Description |
| --- | --- |
| List feedback submissions | Read a page of CRM objects of a specified type. Use the properties query parameter to control which properties are returned. |
| Batch read feedback submissions | Retrieve a batch of CRM objects by their internal IDs or unique property values. |
| Search feedback submissions | Search for CRM objects of a specified type using various filters and criteria. |
| Get feedback submission | Read an object identified by {objectId} in the HubSpot CRM. By default, {objectId} refers to the internal object ID, but you can specify any unique property… |

### Fees

| Operation | Description |
| --- | --- |
| List fees | Retrieve a page of CRM objects of a specified type. Customize the response by selecting specific properties to return using the properties query parameter. |
| Create fee | Create a CRM object with the specified properties and receive a copy of the object, including its ID. |
| Batch archive fees | Archive a batch of CRM objects by their IDs. This endpoint is useful for moving multiple objects to the recycling bin in a single request, streamlining the… |
| Batch create fees | Create a batch of CRM objects of a specified type in HubSpot. This endpoint allows you to create multiple objects in a single request, streamlining the process… |
| Batch read fees | Retrieve a batch of CRM objects by their internal IDs or unique property values. |
| Batch update fees | Update a batch of CRM objects in your HubSpot account. This endpoint allows you to modify multiple objects of the specified type in a single request. |
| Batch upsert fees | Create or update a batch of CRM objects by unique property values. |
| Search fees | Perform a search for CRM objects of a specified type using various filters and criteria. |
| Get fee | Read an object identified by objectId. This endpoint allows you to retrieve details of a specific CRM object using its internal ID or any unique property value… |
| Update fee | Perform a partial update of an Object identified by {objectId}. {objectId} refers to the internal object ID by default, or optionally any unique property value… |
| Archive fee | Move an Object identified by {objectId} to the recycling bin. This operation allows you to archive a specific CRM object by its unique identifier, effectively… |

### Goal targets

| Operation | Description |
| --- | --- |
| List goal targets | Read a page of goal targets. Control what is returned via the properties query param. |
| Create goal target | Create a goal target with the given properties and return a copy of the object, including the ID. |
| Batch archive goal targets | Archive multiple goal targets in a single batch operation using their IDs. |
| Batch create goal targets | Create multiple goal targets in a single batch operation. |
| Batch read goal targets | Retrieve records by record ID or include the idProperty parameter to retrieve records by a custom unique value property. |
| Batch update goal targets | Update multiple goal targets in a single batch operation using their internal IDs or unique property values. |
| Batch upsert goal targets | Create or update records identified by a unique property value as specified by the idProperty query param. |
| Search goal targets | Search for goal targets using specified criteria. |
| Get goal target | Read an Object identified by {goalTargetId}. {goalTargetId} refers to the internal object ID by default, or optionally any unique property value as specified… |
| Update goal target | Perform a partial update of an Object identified by {goalTargetId}or optionally a unique property value as specified by the idProperty query param. |
| Archive goal target | Move an Object identified by {goalTargetId} to the recycling bin. |

### Line items

| Operation | Description |
| --- | --- |
| List line items | Read a page of objects of a specified type in your HubSpot account. You can control the data returned by specifying desired properties through query parameters. |
| Create line item | Create a CRM object with the specified properties and return a copy of the object, including its ID. |
| Batch archive line items | Archive a batch of CRM objects by their IDs. This endpoint allows you to move multiple objects of a specified type to the recycling bin in a single request… |
| Batch create line items | Create a batch of CRM objects of a specified type in your HubSpot account. |
| Batch read line items | Retrieve a batch of CRM objects by their internal IDs or unique property values. |
| Batch update line items | Update a batch of CRM objects in your HubSpot account. This endpoint allows you to modify multiple objects simultaneously by providing their updated properties. |
| Batch upsert line items | Create or update a batch of CRM objects by their unique property values. |
| Search line items | Search for CRM objects of a specified type using various filters and criteria. |
| Get line item | Read an object identified by objectId in your HubSpot account. By default, objectId refers to the internal object ID, but you can specify a unique property… |
| Update line item | Perform a partial update of an Object identified by {objectId}. {objectId} refers to the internal object ID by default, or optionally any unique property value… |
| Archive line item | Move an Object identified by {objectId} to the recycling bin. This operation allows you to archive a specific CRM object, effectively removing it from active… |

### Products

| Operation | Description |
| --- | --- |
| List products | Retrieve a page of CRM objects of a specified type. You can control the data returned by specifying certain properties, associations, and whether to include… |
| Create product | Create a CRM object with the specified properties and return a copy of the object, including its ID. |
| Batch archive products | Archive a batch of CRM objects by their IDs. This endpoint is useful for managing large sets of objects that need to be archived simultaneously. |
| Batch create products | Create a batch of CRM objects with the specified properties. This endpoint allows for the creation of multiple objects in a single request, which can be useful… |
| Batch read products | Read a batch of CRM objects by their internal IDs or unique property values. |
| Batch update products | Update a batch of CRM objects in your HubSpot account. This endpoint allows you to update multiple objects of a specified type by providing their properties in… |
| Batch upsert products | Create or update a batch of CRM objects by unique property values. |
| Search products | Search for CRM objects of a specified type using various filters and criteria. |
| Get product | Read an object identified by objectId. The objectId refers to the internal object ID by default, or optionally any unique property value as specified by the… |
| Update product | Perform a partial update of an Object identified by {objectId}. {objectId} refers to the internal object ID by default, or optionally any unique property value… |
| Archive product | Move an Object identified by {objectId} to the recycling bin. This operation allows you to archive a specific CRM object by its unique identifier, effectively… |

### Quotes

| Operation | Description |
| --- | --- |
| List quotes | Read a page of quotes. Control what is returned via the properties query param. |
| Create quote | Create a quote with the given properties and return a copy of the object, including the ID. Documentation and examples for creating standard quotes is provided. |
| Batch archive quotes | Archive multiple quotes by their IDs in a single request, effectively moving them to the recycling bin. |
| Batch create quotes | Create multiple quotes in a single request by providing a batch of quote objects, each with its own properties and optional associations. |
| Batch read quotes | Retrieve records by record ID or include the idProperty parameter to retrieve records by a custom unique value property. |
| Batch update quotes | Update multiple quotes using their internal IDs or unique property values. |
| Batch upsert quotes | Create or update records identified by a unique property value as specified by the idProperty query param. |
| Search quotes | Execute a search for quotes based on the criteria defined in the request body, such as filters, properties, and sorting options. |
| Get quote | Read an Object identified by {quoteId}. {quoteId} refers to the internal object ID by default, or optionally any unique property value as specified by the… |
| Update quote | Perform a partial update of an Object identified by {quoteId}or optionally a unique property value as specified by the idProperty query param. |
| Archive quote | Move an Object identified by {quoteId} to the recycling bin. |

### Taxes

| Operation | Description |
| --- | --- |
| List taxes | Read a page of CRM objects of a specified type. You can control the data returned by using the properties query parameter to specify which object properties to… |
| Create tax | Create a CRM object with the specified properties and receive a copy of the object, including its ID. |
| Batch archive taxes | Archive a batch of CRM objects identified by their IDs. This endpoint is useful for moving multiple objects to the recycling bin in a single request… |
| Batch create taxes | Create a batch of CRM objects with the specified properties. This endpoint allows you to efficiently create multiple objects in a single request, returning a… |
| Batch read taxes | Retrieve a batch of CRM objects by their internal IDs or unique property values. |
| Batch update taxes | Update a batch of CRM objects in your HubSpot account. This endpoint allows you to modify multiple objects at once by providing their details in the request… |
| Batch upsert taxes | Create or update a batch of CRM objects by unique property values in your HubSpot account. |
| Search taxes | Perform a search on CRM objects of a specified type. This endpoint allows you to filter and sort objects based on various criteria, and retrieve specific… |
| Get tax | Read an object identified by objectId in the specified objectType. |
| Update tax | Perform a partial update of an Object identified by {objectId}. {objectId} refers to the internal object ID by default, or optionally any unique property value… |
| Archive tax | Move an Object identified by {objectId} to the recycling bin. This operation allows you to archive a specific CRM object, making it no longer active but still… |

### Tickets

| Operation | Description |
| --- | --- |
| List tickets | Read a page of objects of a specified type in your HubSpot account. |
| Create ticket | Create a CRM object with the specified properties and return a copy of the object, including its ID. |
| Batch archive tickets | Archive a batch of CRM objects identified by their IDs. This endpoint is useful for moving multiple objects to the recycling bin in a single request… |
| Batch create tickets | Create a batch of CRM objects with the specified properties. This endpoint allows you to create multiple objects in a single request, which can be useful for… |
| Batch read tickets | Retrieve a batch of CRM objects by their internal IDs or unique property values. |
| Batch update tickets | Update a batch of CRM objects in your HubSpot account. This endpoint allows you to modify multiple objects at once by providing their details in the request… |
| Batch upsert tickets | Create or update a batch of CRM objects by their unique property values. |
| Merge tickets | Merge two CRM objects of the same type in your HubSpot account. This operation combines the properties and associations of the specified objects into a single… |
| Search tickets | Search for CRM objects of a specified type using various filters and criteria. |
| Get ticket | Read an object identified by objectId. The objectId refers to the internal object ID by default, or optionally any unique property value as specified by the… |
| Update ticket | Perform a partial update of an Object identified by {objectId}. {objectId} refers to the internal object ID by default, or optionally any unique property value… |
| Archive ticket | Move an object identified by {objectId} to the recycling bin. This operation allows you to archive a specific CRM object by its ID, effectively removing it… |

### Records (any object type, including custom objects)

| Operation | Description |
| --- | --- |
| List records | Read a page of objects of a specified type in your HubSpot account. |
| Create record | Create a CRM object with the specified properties and return a copy of the object, including its ID. |
| Batch archive records | Archive a batch of CRM objects identified by their IDs. This operation is useful for moving multiple objects to the recycling bin in one request, streamlining… |
| Batch create records | Create a batch of CRM objects for a specified object type in HubSpot. |
| Batch read records | Retrieve a batch of CRM objects by their internal IDs or unique property values. |
| Batch update records | Update a batch of CRM objects in your HubSpot account. This endpoint allows you to modify multiple objects at once by providing their details in the request… |
| Batch upsert records | Create or update a batch of CRM objects by unique property values. |
| Merge records | Merge two CRM objects of the same type into a single object. This operation is useful for consolidating duplicate records and ensuring data consistency. |
| Search records | Search CRM objects of a specified type using the provided search criteria. |
| Get record | Read an object identified by objectId. The objectId refers to the internal object ID by default, or optionally any unique property value as specified by the… |
| Update record | Perform a partial update of an object identified by {objectId} in the CRM. |
| Archive record | Move an Object identified by {objectId} to the recycling bin. This operation effectively archives the specified object, making it inactive but not permanently… |

### Associations

| Operation | Description |
| --- | --- |
| Get all association limits | Returns all user configurations available on a given portal |
| Get association limits | Returns user configurations on all association definitions between two object types |
| Create association limits | Batch create user configurations between two object types |
| Delete association limits | Batch delete user configurations between two object types |
| Update association limits | Batch update user configurations between two object types |
| Report high association usage | Requests a report of all objects in the portal which have a high usage of associations |
| Batch remove associations | Batch delete associations for objects |
| Batch create default associations | Create the default (most generic) association type between two object types |
| Batch associate records (labeled) | Batch create associations for objects |
| Batch delete association labels | Batch delete specific association labels for objects. Deleting an unlabeled association will also delete all labeled associations between those two objects |
| Batch read associations | Batch read associations for objects to specific object type. The 'after' field in a returned paging object can be added alongside the 'id' to retrieve the next… |
| List association labels | Returns all association types between two object types |
| Create association label | Create a user defined association definition |
| Update association label | Update a user defined association definition |
| Delete association label | Deletes an association definition |
| Associate records (default) | Create the default (most generic) association type between two object types |
| List associations for a record | Retrieve all associations between a specific record and an object type. Limit 500 per call. |
| Associate records (labeled) | Set association labels between two records. |
| Remove associations between two records | deletes all associations between two records. |

### Lists

| Operation | Description |
| --- | --- |
| Get lists by ID | Retrieve a list of CRM lists in your HubSpot account. This endpoint allows you to filter the lists by their IDs and optionally include filters applied to the… |
| Create list | Create a new list in your HubSpot account using the specified parameters. |
| List folders | Retrieve a list of folders within the CRM lists. This endpoint can be used to navigate through the folder structure by specifying a folder ID. |
| Create folder | Create a new folder within the CRM lists in your HubSpot account. |
| Move list to folder | Move a list to a different folder within your HubSpot account. This operation requires specifying the list and the target folder. |
| Delete folder | Delete a specific folder within the CRM lists by providing the folder's unique identifier. |
| Move folder | Move a folder to a new parent folder within the CRM lists. This operation is useful for reorganizing your folder structure by changing the parent folder of a… |
| Rename folder | Rename an existing folder in the CRM lists by specifying the folder's ID and the new desired name. |
| Get legacy list ID mapping | Retrieve the mapping of legacy list IDs to their current IDs in the HubSpot system. |
| Map legacy list IDs | Map legacy list IDs to their corresponding new IDs in the HubSpot system. |
| Get list by name | Retrieve a specific list by its name and object type ID in your HubSpot account. |
| Batch read list memberships | Retrieve batch membership information for records within specified lists. |
| Get list memberships for a record | Retrieve the list memberships for a specific record within a specified object type. |
| Search lists | Search for lists within your HubSpot account using various criteria. |
| Get list | Retrieve details of a specific list in your HubSpot account using the list's unique identifier. |
| Delete list | Delete a specific list in your HubSpot account using its unique identifier. |
| List members of a list | Retrieve the memberships of a specific list in your HubSpot account. |
| Remove all members from a list | Delete all memberships associated with a specific list in your HubSpot account. |
| Add records to a list | Add memberships to a specified list in your HubSpot account. This endpoint allows you to add multiple memberships to a list identified by the listId. |
| Add and remove records in a list | Update the memberships of a list by adding and removing members in a single operation. |
| Add records from another list | Add memberships to a specified list from another source list. This operation is useful for consolidating list memberships by transferring members from one list… |
| Get list membership join order | Retrieve the join order of memberships for a specific list in your HubSpot account. |
| Remove records from a list | Remove memberships from a specific list in your HubSpot account. This operation is useful for managing list memberships by removing specified records from the… |
| Restore list | Restore a previously deleted list in your HubSpot account. This operation allows you to recover lists that have been removed, ensuring that any associated data… |
| Get list conversion schedule | Retrieve the scheduled conversion details for a specific list in your HubSpot account. |
| Schedule list conversion | Schedule a conversion for a specific list in your HubSpot account. This operation allows you to set a conversion time for the list identified by the listId. |
| Delete list conversion schedule | Delete a scheduled conversion for a specific list in your HubSpot account. |
| Get list size history | Retrieve the size and edits history of a specific list within a defined date range. |
| Update list filters | Update the filters for a specific list in your HubSpot account. This operation allows you to modify the criteria used to include objects in the list. |
| Update list name | Update the name of a specific list in your HubSpot account. This endpoint allows you to change the list's name by specifying the new name as a query parameter. |

### Imports

| Operation | Description |
| --- | --- |
| List imports | Retrieve a list of imports in your HubSpot account. This endpoint allows you to view the imports that have been processed, providing details about each import. |
| Create import | Create a new import in your HubSpot account by uploading files and specifying import settings. |
| Get import | A complete summary of an import record, including any updates. |
| Cancel import | This allows a developer to cancel an active import. |
| Get import errors | Retrieves detailed error records for a specific import operation, enabling you to identify and troubleshoot records that failed during processing. |

### Exports

| Operation | Description |
| --- | --- |
| Start export | Begins exporting CRM data for the portal as specified in the request body |
| Get export task status | Returns the status of the export with taskId, including the URL of the resulting file if the export status is COMPLETE |
| Get export | Retrieve detailed information about a specific CRM export, including its current state and properties. |

### Owners

| Operation | Description |
| --- | --- |
| List owners | Retrieve a paginated list of owners from your HubSpot account. This endpoint allows filtering by email and supports pagination through the 'after' parameter. |
| Get owner | Retrieve details of a specific owner using either their 'id' or 'userId'. |

### Pipelines

| Operation | Description |
| --- | --- |
| List pipelines | Retrieve all pipelines for a specified object type in your HubSpot account. |
| Create pipeline | Create a new pipeline for a specified object type in your HubSpot account. |
| Get pipeline | Retrieve detailed information about a specific pipeline in your HubSpot account. |
| Replace pipeline | Update an existing pipeline in your HubSpot account by specifying the pipeline ID and object type. |
| Update pipeline | Update an existing pipeline in your HubSpot account. This endpoint allows you to modify specific properties of a pipeline, such as its label, display order, or… |
| Delete pipeline | Delete a specific pipeline in your HubSpot account identified by its object type and pipeline ID. |
| Get pipeline audit log | Retrieve audit logs for a specific pipeline in your HubSpot account. |
| List pipeline stages | Retrieve all stages for a specific pipeline within a given object type in your HubSpot account. |
| Create pipeline stage | Create a new stage within a specified pipeline for a given object type in HubSpot. |
| Get pipeline stage | Retrieve details of a specific stage within a pipeline for a given object type in HubSpot. |
| Replace pipeline stage | Update a specific stage within a pipeline for a given object type in HubSpot. |
| Update pipeline stage | Update a specific stage within a pipeline in your HubSpot account. |
| Delete pipeline stage | Delete a specific stage from a pipeline in your HubSpot account. This operation is useful for managing and maintaining your pipeline stages by removing those… |
| Get pipeline stage audit log | Retrieve the audit information for a specific stage within a pipeline in your HubSpot account. |

### Properties

| Operation | Description |
| --- | --- |
| List properties | Read all existing properties for the specified object type and HubSpot account. |
| Create property | Create and return a copy of a new property for the specified object type. |
| Batch archive properties | Archive a provided list of properties. This method will return a 204 No Content response on success regardless of the initial state of the property (e.g. |
| Batch create properties | Create a batch of properties using the same rules as when creating an individual property. |
| Batch read properties | Read a provided list of properties. |
| List property groups | Read all existing property groups for the specified object type and HubSpot account. |
| Create property group | Create and return a copy of a new property group. |
| Get property group | Read a property group identified by {groupName}. |
| Update property group | Perform a partial update of a property group identified by {groupName}. Provided fields will be overwritten. |
| Archive property group | Move a property group identified by {groupName} to the recycling bin. |
| Get property | Read a property identified by {propertyName}. |
| Update property | Perform a partial update of a property identified by { propertyName }. Provided fields will be overwritten. |
| Archive property | Move a property identified by {propertyName} to the recycling bin. |

### Custom object schemas

| Operation | Description |
| --- | --- |
| List custom object schemas | Retrieve all custom object schemas, with options to include property definitions, association definitions, and audit metadata. |
| Create custom object schema | Create a new custom object schema by defining its properties and associations. |
| Batch read custom object schemas | Retrieve details of multiple custom object schemas by providing a batch request with specified inputs. |
| Get custom object schema | Retrieve details of a custom object schema, including its properties and associations, using the object type ID or fully qualified name. |
| Update custom object schema | Update attributes of a custom object schema, such as properties and labels, using the object type ID or fully qualified name. |
| Delete custom object schema | Remove a custom object schema from the account using its object type ID or fully qualified name. |
| Create custom object association | Create a new association between the specified object type and another object type. |
| Delete custom object association | Remove an association between two object types identified by the association identifier and object type. |

### App CRM cards

| Operation | Description |
| --- | --- |
| Get sample card response | Returns an example card detail response. This is the payload with displayed details for a card that will be shown to a user. |
| List cards | Returns a list of cards for a given app. |
| Create card | Defines a new card that will become active on an account when this app is installed. |
| Migrate card views | Swaps a Legacy CRM Card with an App Card in views. Reference the "Migrate a legacy CRM card to an app card" docs for more information |
| Get card | Returns the definition for a card with the given ID. |
| Update card | Update a card definition with new details. |
| Delete card | Permanently deletes a card definition with the given ID. Once deleted, data fetch requests for this card will no longer be sent to your service. |

### Limits

| Operation | Description |
| --- | --- |
| Get association label limits | Returns limits and usage for custom association labels |
| Get record association limits | Returns objects with records approaching or at association limits |
| Get record association limits from an object | Returns objects for which the from object has records approaching or at association limits |
| Get record association limits between two objects | Returns records approaching or at association limits between two objects |
| Get calculated property limits | Returns overall limit and per object usage for calculated properties |
| Get custom object type limits | Returns limits and usage for custom object schemas |
| Get custom property limits | Returns limits and usage per object for custom properties |
| Get pipeline limits | Returns limits and usage per object for pipelines |
| Get record limits | Returns limits and usage per object for records |

### Object library

| Operation | Description |
| --- | --- |
| List object type enablement status | For all object types supporting enablement, returns whether they're enabled or disabled |
| Get object type enablement status | Fetch whether object type is enabled |

### Object tags

| Operation | Description |
| --- | --- |
| List object tags | Retrieve CRM object tags for a specified object type in your HubSpot account. |
| Create object tag | Create a new CRM object tag for a specified object type in your HubSpot account. |
| Get object tag | Retrieve a specific CRM object tag using its unique identifiers. This endpoint is useful for obtaining details about a particular tag associated with a CRM… |
| Replace object tag | Update an existing CRM object tag in your HubSpot account. This operation allows you to modify the properties of a tag identified by its objectTypeId and tagId. |
| Update object tag | Update an existing CRM object tag in your HubSpot account. This endpoint allows you to modify properties of a specific tag identified by its tagId and… |
| Delete object tag | Delete a specific CRM object tag identified by its object type ID and tag ID. |

### Pipeline rules and approvals

| Operation | Description |
| --- | --- |
| Get pipeline rules | Retrieve the rules associated with a specific pipeline in your HubSpot account. |
| Replace pipeline rules | Update the rules for a specific pipeline in your HubSpot account. |
| Update pipeline rules | Update the rules for a specific pipeline within a given object type in HubSpot. |
| Delete pipeline rules | Delete a specific set of pipeline rules associated with a given object type and pipeline ID in your HubSpot account. |
| Start pipeline approval | Initiate the approval process for a specific pipeline within a given object type. |
| Get pipeline approval | Retrieve the approval status of a specific object within a pipeline. |
| Get stage edit permissions | Retrieve the stage edit permissions for a specific pipeline in your HubSpot account. |

### Property validation rules

| Operation | Description |
| --- | --- |
| List property validation rules | Read all properties with validation rules for a given object. |
| List validation rules for a property | Read a property's validation rules identified by {propertyName}. |
| Get property validation rule | Retrieve a specific validation rule for a property identified by its name and rule type. |
| Update property validation rule | Update a specific validation rule for a property identified by its name and rule type. |

### Recurring tasks

| Operation | Description |
| --- | --- |
| Create recurring task | Create a new task series in the HubSpot CRM. This endpoint allows you to start a series of tasks by providing the necessary properties and series details. |
| Get recurring task | Retrieve details of a specific task series using its unique identifier. |
| Update recurring task | Update the details of a specific task series in your HubSpot account. |
| Stop recurring task | Delete a specific task series in your HubSpot account using its unique identifier. This operation permanently removes the task series, and it cannot be undone. |

### Deal splits

| Operation | Description |
| --- | --- |
| Batch read deal splits | Read a batch of deal split objects by their associated deal object internal ID |
| Batch upsert deal splits | Create or replace deal splits for deals with the provided IDs. Deal split percentages for each deal must sum up to 1.0 (100%) and may have up to 8 decimal… |

### Forecast types

| Operation | Description |
| --- | --- |
| List forecast types | Returns all forecast types configured for the portal. Forecast types define which properties are used to calculate forecasts. |
| Get forecast type | Retrieve a specific forecast type by its ID from the HubSpot account. |

### Calling extensions and transcripts

| Operation | Description |
| --- | --- |
| Transcribe inbound call | This endpoint allows you to submit information about an inbound call to the CRM system. |
| Mark call recording ready | This endpoint is used to mark a call recording as ready. It requires the engagementId to identify the specific recording. |
| Get calling extension settings | Retrieve the current settings of the calling extension for the specified appId. |
| Create calling extension settings | Create new settings for the calling extension associated with the specified appId. |
| Update calling extension settings | Modify existing calling extension settings for the specified appId. Only the fields provided in the request will be updated. |
| Delete calling extension settings | Remove the calling extension settings associated with the specified appId. This action cannot be undone. |
| Get channel connection settings | Access the current channel connection settings for the specified app. |
| Create channel connection settings | Establish new channel connection settings for the specified app. |
| Update channel connection settings | Modify the existing channel connection settings for the specified app. |
| Delete channel connection settings | Delete the channel connection settings associated with the specified app. |
| Create call transcript | Create a new transcript for a call in your HubSpot account. This endpoint allows you to submit the details of a call transcript, including engagement ID and… |
| Get call transcript | Retrieve a specific call transcript by its unique identifier. This endpoint allows you to access the details of a transcript, including its creation and update… |
| Delete call transcript | Delete a specific call transcript from your HubSpot account using its unique identifier. |

### Video conferencing extension

| Operation | Description |
| --- | --- |
| Get video conferencing settings | Fetch video conference extension settings for your app |
| Save video conferencing settings | Create or update video conference extension settings for your app |
| Delete video conferencing settings | Delete video conference extension settings for your app |

## Troubleshooting

| Symptom | Cause and fix |
| --- | --- |
| 401 Unauthorized on every call | The token is expired, revoked or for another account. Create a new token, or sign in again for OAuth. |
| 403 Forbidden or `MISSING_SCOPES` | The token or app lacks a scope the operation needs. Add the scope in HubSpot. For OAuth, sign in again after you change scopes. |
| HubSpot shows a redirect URL mismatch during sign-in | The redirect URL on your HubSpot app does not match the one on the connector's **Security** tab. Copy it again. |
| HubSpot reports a scope error at sign-in | Your HubSpot app has no scopes or the wrong ones. Update the app's required scopes, then sign in again. |
| 429 Too Many Requests | You reached HubSpot's API rate limit. Wait and retry with a narrower request. The MCP tools retry automatically. |
| The agent cannot find the operation | Ask for it by what it does, for example "create a contact". `scan` matches on intent. Pass `domain` (for example `associations`) to narrow the results. |
| App CRM card operations return 401 | These operations use a HubSpot developer API key, not the connection. Enter it in the `hapikey` parameter. |

## Related connectors

HubSpot is split across several connectors so that each one stays within Power Platform size limits. Use the one that matches the area you need:

| Connector | Area |
| --- | --- |
| [HubSpot CRM V3](../HubSpot%20CRM%20V3/readme.md) (this connector) | CRM objects |
| [HubSpot CMS V3](../HubSpot%20CMS%20V3/readme.md) | Blogs, pages and HubDB |
| [HubSpot Conversations V3](../HubSpot%20Conversations%20V3/readme.md) | Threads, inboxes and channels |
| [HubSpot Engagements V3](../HubSpot%20Engagements%20V3/readme.md) | Calls, emails, meetings, notes and tasks |
| [HubSpot Files V3](../HubSpot%20Files%20V3/readme.md) | Files and folders |
| [HubSpot Marketing V3](../HubSpot%20Marketing%20V3/readme.md) | Marketing email, transactional email and communication preferences |
| [HubSpot Settings V3](../HubSpot%20Settings%20V3/readme.md) | Account information, users, roles and teams |

The [HubSpot plugin](../Copilot%20Plugins/HubSpot/README.md) for Microsoft Copilot uses HubSpot's remote MCP server instead of these connectors.

## Attribution

HubSpot is a trademark of HubSpot, Inc. This connector is independent and is not endorsed by HubSpot.
