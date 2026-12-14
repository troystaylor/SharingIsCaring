# Coupa

Dual-purpose connector for the Coupa procurement platform. One deployment gives you:

- **134 connector operations** for Power Automate, Power Apps and Logic Apps. They cover every Coupa Core API [reference data resource](https://docs.coupa.com/en/developer-documentation/the-coupa-core-api/resources/reference-data-resources) that has documented endpoints, plus purchase orders, invoices, requisitions, approvals, contracts, expense reports and receipts.
- **An MCP endpoint** (`InvokeMCP`) with **18 tools** for Copilot Studio.

Includes a matching [Copilot plugin](../Copilot%20Plugins/Coupa/) that gives Copilot Cowork task skills on top of this connector.

## Publisher: Troy Taylor

## Prerequisites

- A Coupa instance with API access enabled
- An OAuth 2.0 / OIDC client in Coupa (**Setup > Integrations > OAuth2/OpenID Connect Clients**) using the **Authorization Code** grant
- A Power Platform environment where you can create custom connectors, and the Power Platform CLI (`pac`)
- (Optional) An Azure Application Insights resource for telemetry

## Setup

Do these steps in order. The connector's redirect URL doesn't exist until the connector is deployed, so you register it with Coupa last.

### 1. Create the Coupa OIDC client

1. In Coupa, go to **Setup > Integrations > OAuth2/OpenID Connect Clients** and select **Create**.
2. Choose the **Authorization Code** grant type and name the client (for example, `Power Platform Connector`).
3. Choose a **Client Purpose** and complete the acknowledgment. Coupa requires both before you can save.
4. Enter any valid HTTPS URL as a temporary **Redirect URI**. You replace it in step 4.
5. Assign the scopes in [Scopes](#scopes). Coupa rejects the whole sign-in if the connector requests a scope the client doesn't have, so the client needs every scope in the connector's scope list (or you trim the list, as described below).
6. Save, and note the **Client ID** and **Client Secret**.

### 2. Fill in the placeholders

| File | Replace |
|------|---------|
| `apiDefinition.swagger.json` | `YOUR_INSTANCE.coupahost.com` in `host`, and `YOUR_INSTANCE` in the `securityDefinitions` URLs, with your Coupa instance name |
| `apiProperties.json` | `YOUR_CLIENT_ID` with your client ID, and `YOUR_INSTANCE` in `AuthorizationUrl`, `TokenUrl` and `RefreshUrl` |
| `script.csx` | (Optional) `APP_INSIGHTS_CONNECTION_STRING`, from **Azure Portal > Application Insights > Overview > Connection String**. Leave it empty to turn telemetry off. |

Edit a copy of the folder if you plan to keep the originals clean. Don't put the client secret in `apiProperties.json`; you enter it after the connector is created.

### 3. Deploy the connector

```powershell
pac connector create `
  --api-definition-file apiDefinition.swagger.json `
  --api-properties-file apiProperties.json `
  --script-file script.csx `
  --environment <YOUR_ENVIRONMENT_ID>
```

Then open the connector in Power Apps (**Custom connectors > Edit > Security**), enter your Coupa **Client secret** and select **Update connector**.

The definition is large because it describes 134 operations. If the upload is rejected or times out, deploy a minified copy:

```powershell
python -c "import json; d=json.load(open('apiDefinition.swagger.json')); json.dump(d, open('apiDefinition.min.json','w'), separators=(',',':'))"
```

Then pass `apiDefinition.min.json` as the API definition file. In an environment without Dataverse, use `paconn create` with the same files and `--secret <YOUR_CLIENT_SECRET>` instead.

### 4. Register the redirect URL with Coupa

Power Platform generates a unique redirect URL for the deployed connector. Read it back and add it to the OIDC client's **Redirect URI** list in Coupa (replacing the temporary one):

```powershell
pac connector download --connector-id <YOUR_CONNECTOR_ID> --outputDirectory ./verify
# properties.connectionParameters.token.oAuthSettings.redirectUrl
```

If you deploy the connector to more than one environment, each environment has its own redirect URL. Register all of them.

### 5. Create a connection

Create a connection to the connector and sign in with your Coupa account. Every call then runs as you, so Coupa roles, content groups and account groups apply.

## Scopes

The connector requests these scopes. Coupa reference data scopes are shared across several resources.

| Scope | Needed for |
|-------|------------|
| `core.common.read` / `core.common.write` | Addresses, announcements, content groups, currencies, departments, exchange rates, lookup values, payment terms, shipping terms |
| `core.accounting.read` / `core.accounting.write` | Accounts, account types, account validation rules |
| `core.budget.read` | Budget lines (read) |
| `core.business_entity.read` | Business entities (read) |
| `core.financial_counterparty.read` | Financial counterparties (read) |
| `core.integration.read` | Data file sources (read) |
| `core.item.read` / `core.item.write` | Items |
| `core.project.read` / `core.project.write` | Projects and tasks |
| `core.supplier.read` / `core.supplier.write` | Suppliers, supplier information, supplier remit-to addresses |
| `core.user.read` / `core.user.write` | Users |
| `core.invoice.read` / `core.invoice.write` | Invoices, invoice remit-to addresses, matching allocations, tax registrations |
| `core.purchase_order.read` / `core.purchase_order.write` | Purchase orders and lines |
| `core.requisition.read` / `core.requisition.write` | Requisitions |
| `core.approval.read` | Approvals |
| `core.contract.read` | Contracts and contract legal documents (read) |
| `core.expense.read` | Expense reports |
| `offline_access` | Refresh tokens |

**Optional write scopes.** Add these to the `scopes` value in `apiProperties.json` and to the Coupa client only if you use the matching operations:

| Scope | Operations |
|-------|------------|
| `core.budget.write` | `CreateBudgetLine`, `UpdateBudgetLine` |
| `core.business_entity.write` | `CreateBusinessEntity`, `UpdateBusinessEntity` |
| `core.financial_counterparty.write` | `CreateFinancialCounterparty`, `UpdateFinancialCounterparty` |
| `core.contract.write` | `DeleteContractLegalDocument` |

Supplier information sites and supplier information tax registrations use scopes that Coupa lists in the OIDC client scope picker under the supplier information site and tax registration names (`core.supplier_information_tax_registrations.read`, `.write` and `.delete` for tax registrations). Add the ones you need to the client and to `scopes`.

**Trim what you don't use.** If you only need read access, remove the `.write` scopes (and the operations that need them) from `scopes` and from the Coupa client.

## Operations

### Reference data

| Resource | Operations |
|----------|------------|
| Accounts | `ListAccounts`, `GetAccount`, `CreateAccount`, `UpdateAccount`, `ListFavoriteAccounts`, `ListRecentAccounts` |
| Account types | `ListAccountTypes`, `GetAccountType`, `CreateAccountType` |
| Account validation rules | `ListAccountValidationRules`, `GetAccountValidationRule`, `CreateAccountValidationRule`, `UpdateAccountValidationRule` |
| Addresses | `ListAddresses`, `GetAddress`, `CreateAddress`, `UpdateAddress` |
| Announcements | `ListAnnouncements`, `GetAnnouncement` |
| Budget lines | `ListBudgetLines`, `GetBudgetLine`, `CreateBudgetLine`, `UpdateBudgetLine` |
| Business entities | `ListBusinessEntities`, `GetBusinessEntity`, `CreateBusinessEntity`, `UpdateBusinessEntity` |
| Content groups | `ListBusinessGroups`, `GetBusinessGroup`, `CreateBusinessGroup`, `UpdateBusinessGroup` |
| Currencies | `ListCurrencies`, `GetCurrency` |
| Data file sources | `ListDataFileSources`, `GetDataFileSource` |
| Departments | `ListDepartments`, `GetDepartment`, `CreateDepartment`, `UpdateDepartment` |
| Exchange rates | `ListExchangeRates`, `GetExchangeRate`, `CreateExchangeRate`, `UpdateExchangeRate` |
| Financial counterparties | `ListFinancialCounterparties`, `GetFinancialCounterparty`, `CreateFinancialCounterparty`, `UpdateFinancialCounterparty` |
| Items | `ListItems`, `GetItem`, `CreateItem`, `UpdateItem` |
| Legal documents | `ListContractLegalDocuments`, `GetContractLegalDocument`, `DeleteContractLegalDocument` |
| Lookup values | `ListLookupValues`, `GetLookupValue`, `CreateLookupValue`, `UpdateLookupValue` |
| Matching allocations | `ListMatchingAllocations` |
| Payment terms | `ListPaymentTerms`, `GetPaymentTerm`, `CreatePaymentTerm`, `UpdatePaymentTerm` |
| Projects | `ListProjects`, `GetProject`, `CreateProject`, `UpdateProject` |
| Remit-to addresses | `ListSupplierAddresses`, `GetSupplierAddress`, `CreateSupplierAddress`, `UpdateSupplierAddress`, `DeleteSupplierAddress`, `ListInvoiceRemitToAddresses`, `GetInvoiceRemitToAddress` |
| Shipping terms | `ListShippingTerms`, `GetShippingTerm`, `CreateShippingTerm`, `UpdateShippingTerm` |
| Suppliers | `ListSuppliers`, `GetSupplier`, `CreateSupplier`, `UpdateSupplier` |
| Supplier information | `ListSupplierInformation`, `GetSupplierInformation`, `CreateSupplierInformation`, `UpdateSupplierInformation` |
| Supplier information sites | `ListSupplierInformationSites`, `GetSupplierInformationSite`, `CreateSupplierInformationSite`, `UpdateSupplierInformationSite`, `DeleteSupplierInformationSite` |
| Supplier information tax registrations | `GetSupplierInformationTaxRegistration`, `CreateSupplierInformationTaxRegistration`, `UpdateSupplierInformationTaxRegistration`, `DeleteSupplierInformationTaxRegistration` |
| Tasks | `ListTasks`, `GetTask`, `CreateTask`, `UpdateTask`, `DeleteTask`, `ListProjectTasks` |
| Tax registrations | `ListTaxRegistrations`, `GetTaxRegistration`, `CreateTaxRegistration`, `UpdateTaxRegistration` |
| Users | `ListUsers`, `GetUser`, `CreateUser`, `UpdateUser` |

Coupa documents the Payment Type, Proxy Supplier and Rate Card resources without endpoints, so the connector has no operations for them.

### Transactional

| Area | Operations |
|------|------------|
| Purchase orders | `ListPurchaseOrders`, `GetPurchaseOrder`, `CreatePurchaseOrder`, `UpdatePurchaseOrder`, `IssuePurchaseOrder`, `CancelPurchaseOrder`, `ClosePurchaseOrder`, `ListPurchaseOrderLines` |
| Invoices | `ListInvoices`, `GetInvoice`, `CreateInvoice`, `UpdateInvoice`, `SubmitInvoice`, `VoidInvoice` |
| Requisitions | `ListRequisitions`, `GetRequisition`, `CreateRequisition`, `UpdateRequisition` |
| Approvals | `ListApprovals`, `GetApproval` |
| Expense reports | `ListExpenseReports`, `GetExpenseReport` |
| Contracts | `ListContracts`, `GetContract` |
| Receipts | `ListReceipts` |

### Query options

List operations return up to 50 records. Use `offset` and `limit` to page. Most list operations take resource-specific filters (for example `name`, `code`, `active`) and these advanced options:

- `order_by` and `dir` to sort
- `fields` to return only some fields, as a JSON array such as `["id","name"]`
- `updated-at[gt_or_eq]` to return only records changed since a date

Create and update operations take an advanced `return_object` option (`limited`, `shallow` or `none`) that controls how much of the saved record Coupa returns.

## MCP tools

The `InvokeMCP` operation exposes 18 tools to Copilot Studio.

| Tool | Description |
|------|-------------|
| `list_purchase_orders`, `get_purchase_order` | Query and read purchase orders |
| `list_invoices`, `get_invoice` | Query and read invoices |
| `list_requisitions`, `get_requisition` | Query and read requisitions |
| `list_suppliers`, `get_supplier` | Query and read suppliers |
| `list_approvals` | Query approvals |
| `list_contracts`, `get_contract` | Query and read contracts |
| `list_users` | Query users |
| `list_expense_reports` | Query expense reports |
| `describe_reference_data` | Show the reference data resources, their filters and what a create needs |
| `list_reference_data` | Query any supported reference data resource with filters, sorting, paging and field selection |
| `get_reference_data` | Read one reference data record by ID |
| `create_reference_data` | Create a reference data record |
| `update_reference_data` | Update a reference data record |

`list_reference_data` takes a `resource` name (for example `accounts`, `departments`, `exchange_rates`, `lookup_values`) and filters written as `field=value` or `field[operator]=value`. Operators are `contains`, `starts_with`, `ends_with`, `blank`, `gt`, `lt`, `gt_or_eq`, `lt_or_eq`, `not_eq` and `in`. Lists return 25 records by default and are capped at 50. Results larger than about 80,000 characters are truncated, so use `fields` and filters to keep them small.

The create and update tools are marked as changing data, so ask your agent to confirm with the user before it calls them. None of the MCP tools delete data.

## Application Insights telemetry

When `APP_INSIGHTS_CONNECTION_STRING` is set, the connector logs these events:

| Event | Description |
|-------|-------------|
| `RestOperation` | Each REST operation, with the operation ID |
| `McpRequest` | Each MCP JSON-RPC method call |
| `McpError` | Parse and internal errors, with the error type and message |
| `RequestCompleted` | Each MCP request, with its duration in milliseconds |

Every event carries a `CorrelationId`. Leave the value empty to turn telemetry off.

## Design notes

- **Deletes.** Coupa doesn't allow deleting most resources. Set `active` to `false` with an update instead. Five documented exceptions have delete operations: contract legal documents, supplier remit-to addresses, supplier information sites, supplier information tax registrations and tasks. These permanently remove the record.
- **JSON only.** Coupa requires matching `Content-Type` and `Accept` headers. The script sets both for you.
- **Reference fields.** Fields that point at other records (for example `currency`, `country`, `account-type`) take an object that identifies the record, such as `{"code": "USD"}` or `{"name": "Corporate"}`. The record must already exist in Coupa.
- **Account segments.** Create and update bodies for accounts, budget lines and account validation rules include `segment-1` through `segment-10`. The responses describe up to 20.
- **Tokens.** Access tokens expire after 24 hours and refresh tokens after 90 days.
- **Timing.** Coupa recommends waiting about 5 seconds between creating a token and the first API call.

## Troubleshooting

| Symptom | Cause and fix |
|---------|---------------|
| Sign-in fails with `invalid_scope` | The Coupa OIDC client is missing a scope that the connector requests. Add the scope to the client, or remove it from `scopes` in `apiProperties.json` and redeploy. |
| Sign-in fails with a redirect URI error | The connector's generated redirect URL isn't registered on the Coupa OIDC client. See step 4. |
| `403 Forbidden` on one operation | The signed-in user or the OIDC client lacks the scope or Coupa role for that resource, or an IP allowlist or content group restriction applies. |
| `ListMatchingAllocations` returns an error | Coupa requires an invoice line ID or invoice header IDs. Provide one of them. |
| Create or update returns a validation error | A referenced record (currency, country, chart of accounts, lookup) doesn't exist, or a required field is missing. Call `describe_reference_data` for the fields a create needs. |
| The connector upload is rejected or times out | The definition is large. Deploy a minified copy, as described in step 3. |

## Known limitations

- Country-specific compliance fields are not included in the schema definitions to keep the connector manageable.
- The GraphQL endpoint and CSV flat file operations are not supported. Use the REST operations.
- Actions that Coupa documents without request fields, such as copying an account type or adjusting a budget line, are not included.
