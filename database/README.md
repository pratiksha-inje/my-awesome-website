# SQL Server setup

This folder contains a versioned schema migration and explicitly development-only product seeds. The migration is designed for the current legacy `Users`, `Orders`, and `Payments` tables described in the project. Review it against a fresh backup and a staging restore before applying it.

## Connection configuration

Set `DB_CONNECTION_STRING` in the app-local `.env` file. Never commit `.env`; use `.env.example` as the variable-name template.

SQL Authentication example:

```text
DB_CONNECTION_STRING=Server=localhost\SQLEXPRESS;Database=ECommerceDB;User Id=urbanmart_app;Password=<local-secret>;Encrypt=True;TrustServerCertificate=True;
```

Create a least-privilege SQL login/user for the app. Avoid using `sa`.

For local Windows Authentication, install the project's optional dependencies and the Microsoft ODBC Driver 18 for SQL Server. Start the API under a Windows account with database access and set these variables in the app-local `.env`:

```text
DB_AUTH_MODE=windows
DB_CONNECTION_STRING=Driver={ODBC Driver 18 for SQL Server};Server=localhost\SQLEXPRESS;Database=ECommerceDB;Trusted_Connection=yes;Encrypt=yes;TrustServerCertificate=yes;
```

Use the instance name configured on your machine. The example trusts the certificate for local development. Leave `DB_AUTH_MODE` unset for SQL Authentication. Call `GET /api/ready` to verify the API can run a read-only query on the configured database.

## Migration sequence

1. Stop API writers and make a verified backup.
2. Restore that backup into a non-production database and inspect row counts and relationships.
3. Apply `migrations/001_normalize_ecommerce_schema.sql` to that staging database with SSMS or `sqlcmd`.
4. Resolve any deliberate `THROW` validation failure before retrying. The script refuses ambiguous user mappings, duplicate payment IDs, invalid existing payment links, and payments that cannot be paired to an order.
5. Deploy the backend contract that uses `Orders.UserId`, `Orders.TotalAmount`, `Orders.CreatedAt`, and `Payments.ProviderPaymentId` before running this migration against the app's database. The current Node API still expects the old column names.
6. Run `seeds/001_dev_products.sql` only in a development database. It inserts clearly marked sample SKUs; it is not production catalog data.

The migration adds `Products`, `Addresses`, and `OrderItems`; links legacy orders to `Users`; backfills a `Payments` row for each legacy order; makes payment-to-order linkage required; and adds primary/foreign keys, checks, unique keys, and lookup indexes. The current legacy schema contains no order-line/product source, so historical `OrderItems` are intentionally not fabricated. Legacy email/payment ID columns are retained on Orders/Payments during this compatibility stage; do not remove them until the Part B backend no longer depends on them and a later migration is reviewed.

## Backup and restore

Example backup (choose a SQL Server service-accessible path that does not overwrite an existing backup):

```sql
BACKUP DATABASE [ECommerceDB]
TO DISK = N'D:\SqlBackups\ECommerceDB_pre_v001.bak'
WITH COPY_ONLY, CHECKSUM, STATS = 10;

RESTORE VERIFYONLY
FROM DISK = N'D:\SqlBackups\ECommerceDB_pre_v001.bak'
WITH CHECKSUM;
```

Periodically test restoring to a separate database, for example `ECommerceDB_RestoreCheck`, using SSMS. Do not restore over the live database as a routine test. Keep encrypted, access-controlled backups with retention appropriate to the data, and record a restore test before production migrations.
