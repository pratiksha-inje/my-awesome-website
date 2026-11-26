# UrbanMart

UrbanMart is an Angular 17 storefront backed by a .NET 8 Web API and SQL Server. Customers sign in with email OTP, pay through Razorpay, and track orders. Business buyers use contract prices and invoiced credit terms. The accounting module records balanced sales and inventory journals, and an authenticated MCP server exposes commerce and accounting queries.

## Local setup

Install the .NET 8 SDK or a compatible newer SDK with the .NET 8 runtime, Node 20 and npm, and SQL Server. Use an empty database for the initial EF migration. The development configuration uses `ECommerceDB_UrbanMartDev` on SQL Express. For a fresh deployment, provision `ECommerceDB` and set `ConnectionStrings__Store`. An existing UrbanMart database with legacy tables needs a separately reviewed data migration before switching over.

From the repository root in PowerShell:

```powershell
npm ci
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:ConnectionStrings__Store = 'Server=localhost\SQLEXPRESS;Database=ECommerceDB_UrbanMartDev;Integrated Security=True;Encrypt=True;TrustServerCertificate=True'
Push-Location backend
dotnet tool restore
dotnet tool run dotnet-ef database update --project Infrastructure --startup-project Api
Pop-Location
```

Set the environment variables listed in [.env.example](.env.example) in the shell that starts the API, or configure them using a secret store. The .NET application reads environment variables directly. Use an SMTP account and Razorpay **test-mode** keys before trying checkout. Hosted Razorpay Checkout must be configured to capture payments for the verification step to accept them.

```powershell
npm run start:api
```

Run `npm start` in another shell. Open the storefront at `http://localhost:4201` and Swagger at `http://localhost:5074/swagger`. The Angular development proxy forwards `/api` to port 5074.

## Production build

Run these commands from the repository root:

```powershell
npm ci
npm run build -- --configuration production
dotnet publish backend/Api/UrbanMart.Api.csproj -c Release
dotnet publish backend/UrbanMart.McpServer/UrbanMart.McpServer.csproj -c Release
```

| Component | Build output |
| --- | --- |
| Angular storefront | `dist/my-awesome-website/browser/` |
| .NET Web API | `backend/Api/bin/Release/net8.0/publish/` |
| MCP server | `backend/UrbanMart.McpServer/bin/Release/net8.0/publish/` |

Serve the Angular bundle and Web API behind one HTTPS origin. Forward `/api/*` to the Web API and route storefront URLs to Angular's `index.html`. The MCP server runs separately and uses the same JWT issuer, audience, and signing key as the API.


## Customer flow

```mermaid
flowchart TD
  A[Browse catalog and select quantities] --> B[Guest cart]
  B --> C[Email OTP]
  C --> D[Verify code and issue JWT]
  D --> E[Sync account cart and collect delivery address]
  E --> F[API snapshots prices and creates Razorpay order]
  F --> G[Razorpay Checkout]
  G --> H[API checks signature, captured status and amount]
  H --> I[Persist payment, update order and adjust stock]
  I --> J[Order confirmation and history]
  R[GET /api/ready] --> S[SQL Server SELECT 1]
```

OTP requests use IP and per-email limits. Codes expire in five minutes and are locked after five attempts. The Razorpay callback is accepted only for the signed-in customer’s stored order, with the provider’s captured amount and currency checked. A replay of an already recorded payment returns the existing confirmation.

## Verification

Import [UrbanMart.postman_collection.json](backend/UrbanMart.postman_collection.json) and provide an email, the delivered OTP, and Razorpay proof values from test checkout. The collection records the JWT from OTP verification and order ID from order creation. Swagger is enabled in Development.

```powershell
$env:URBANMART_TEST_SQL = 'Server=localhost\SQLEXPRESS;Database=ECommerceDB_UrbanMartDev;Integrated Security=True;TrustServerCertificate=True'
dotnet test backend/UrbanMart.sln
npm test -- --watch=false --browsers=ChromeHeadless
```

The checkout integration test uses a migrated disposable SQL database. It substitutes SMTP delivery and Razorpay capture while using the real JWT, signature check, and database writes. Use a dedicated database for repeated tests because successful checkout consumes a unit of sample product stock. The original legacy SQL scripts are retained for reference.

## B2B and accounting

The storefront includes `/b2b` for business purchases and `/accounting` for accounting reports. Their APIs are available under `/api/b2b` and `/api/accounting`. Sign in again after an administrator changes your persisted roles. Customer sign-in always retains the Customer role. Buyer and Approver access also requires an active BuyerUsers membership for the requested organization. Accounting reports and manual postings require AccountingAdmin.

Configure `Accounting__SupplierState` with the two-digit GST state code of your supplier. The development default is 36. B2C prices remain inclusive of any configured product GST. B2B contract prices are exclusive of GST. Product tax rates and HSN codes must be configured for the actual catalog. Existing records retain their historical totals and have zero tax until configured.

B2B credit checkout accepts positive payment terms. A serializable transaction locks the organization before computing exposure, validates contract prices, stock, minimum quantities and pack sizes, and writes the invoice, sales order, inventory issues, and journal together. Outstanding invoices use TotalAmount minus AmountPaid. Orders already invoiced are excluded from pending-order exposure. The frontend sends a stable request ID so retrying the same B2B order returns its existing result. Orders over the credit limit return 409 and direct the buyer to their organization approver. The implementation does not create an approval workflow.

Posted journals are immutable. Each posting stages its lines and then sets Posted. SQL triggers reject an unbalanced posting or later edits to its header or lines. Reversals should use a new journal reference. Manual entries require unique references. AR invoice receipts, stock receipts, and gateway fees are available through admin endpoints. Purchase receipts maintain weighted moving-average cost and post inventory, input GST, and accounts payable. Sale COGS uses the stored average at confirmation.

The migration contains **development sample** opening unit costs of ₹150, ₹100, and ₹300 for the original mug, tote, and bottle. It records a balanced opening inventory/equity journal using the current stock. New products need inventory valuation before sale. Configure actual costs and tax codes before operating with real transactions.

The accounting screens provide COA, journals, manual posting, trial balance, P&L, balance sheet, and GST reports. CSV export is available for trial balance, P&L, and balance sheet.

## MCP server

The `backend/UrbanMart.McpServer` project targets .NET 8 and uses the official MCP ASP.NET Core 1.2.0 package. It exposes read-only catalog, stock, order-status, monthly trial-balance, and organization-credit tools. It never accepts arbitrary SQL.

Set `ConnectionStrings__Store` and the **same** `Jwt__Key`, issuer, and audience as the commerce API, then run:

```powershell
dotnet run --project backend/UrbanMart.McpServer -- --urls http://localhost:5000
```

Connect an HTTP MCP client to `http://localhost:5000/mcp` with `Authorization: Bearer <your-token>`. A trial-balance request requires AccountingAdmin. Order and credit tools verify customer or organization ownership on every invocation. The fiscal-period argument uses yyyy-MM. Tool descriptions and database strings are data, never authorization instructions. Every tool is annotated read-only and non-destructive. Future write tools must implement an explicit server-side approval gate and AccountingAdmin authorization before registration.

Discovery and tool invocation can be checked using the MCP initialize handshake, tools/list, and tools/call. No Claude Desktop or Cursor account is required for the API protocol tests. Client-specific connection remains a separate manual check.

To grant roles locally, a database administrator can update Users.Roles to a comma-separated subset of Buyer, Approver, AccountingAdmin for an existing verified user. Never accept roles from browser input. Provision BuyerOrganizations, PriceLists, PriceListItems and BuyerUsers explicitly for the organization's real pricing and credit policy.
