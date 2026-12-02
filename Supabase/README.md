# CodeNect WinForms on Supabase

## Open the project

Build and run the existing Visual Studio solution with the .NET Framework 4.8 developer pack. Restore the NuGet packages before building. The compiled application uses Npgsql and connects to the private `codenect` schema in Supabase PostgreSQL.

The shared `CodeNectDataGridView` control applies the maroon `#b33939` header, alternating rows, horizontal separators, and capsule-shaped action buttons. Forms keep their column widths, data formats, editability, and action buttons.

The CodeNect Supabase project has 30 tables and 1,794 rows from the supplied dump. In the Table Editor, choose the `codenect` schema. The import preserved IDs. Thirteen image fields held binary data with embedded NUL bytes in MySQL text columns and were set to NULL. Recover those images from the source files or a binary-safe export.

## Configure another Windows installation

1. Open **Connect** in Supabase and use the direct endpoint or the IPv4-compatible **Session pooler**. The PostgreSQL database is `postgres`. Use a dedicated application login with privileges on the `codenect` schema.
2. Download the Supabase root CA certificate from **Database Settings → SSL Configuration**.
3. Set the per-user `CODENECT_POSTGRES_CONNECTION` environment variable with an ADO.NET connection string like this. Use the endpoint and role password for that installation.

   ```text
   Host=<session-pooler-host>;Port=5432;Database=postgres;Username=codenect_winforms.<project-ref>;Password=<role-password>;SSL Mode=VerifyFull;Root Certificate=C:\path\to\prod-ca-2021.crt
   ```

   The app enforces certificate and hostname verification, sets the PostgreSQL search path to `codenect`, and uses the `Asia/Manila` session time zone. The direct endpoint uses the role name without the project suffix.

The database role is for trusted workstations. Its permissions allow the desktop application to read and write application tables. Keep its password out of source control. Keep `codenect` outside the Supabase Data API exposed schemas.

## SQL and example CRUD

- [schema.sql](schema.sql) creates the schema for a new environment.
- [SupabaseConnection.vb](SupabaseConnection.vb) and [InventoryCrud.vb](InventoryCrud.vb) are standalone async examples. The WinForms project uses its own integrated connection module and form-specific SQL.
- Legacy SQL Server and Access source files that are excluded from the Visual Studio project retain their original database code. They reference legacy objects absent from the dump.

[Supabase connection guide](https://supabase.com/docs/guides/database/connecting-to-postgres) · [Supabase database TLS](https://supabase.com/docs/guides/platform/ssl-enforcement)

## Saved Stock Out selections

`stock_receive_rtv_links` keeps selected RTV quantities on the source PO after **Save Quantities**. Products already saved to a PO are hidden only in the Stock Receive RTV picker; the regular RTV report history stays visible. Linking a completed return does not deduct inventory again.

The migration in `Supabase/migrations/*_persist_stock_receive_rtv_links.sql` adds this private table and grants the existing `codenect_winforms` desktop role access. It has already been applied to the connected project. The table is included in `schema.sql` for new installations.