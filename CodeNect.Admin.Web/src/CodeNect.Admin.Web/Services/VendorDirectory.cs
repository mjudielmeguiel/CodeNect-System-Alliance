using Microsoft.EntityFrameworkCore;

namespace CodeNect.Admin.Web.Services;

public record VendorEntry(string Code, string Name, string Branch, string Contact, string Email,
    string Address, string Status, string PaymentTerms, int? Id, string PaymentMethod, string SalesPerson, string Version);

public record VendorProduct(string Barcode, string Description, string Brand, string Category,
    string Size, string Unit, int? Available, string Availability, decimal? CaseCost);

public partial class AdminService
{
    public async Task<List<VendorEntry>> GetVendorsAsync()
    {
        var scope = await GetAccountScopeAsync();
        await using var context = await _dbFactory.CreateDbContextAsync();
        await context.Database.OpenConnectionAsync();
        await using var command = Command(context.Database.GetDbConnection(), @"
            WITH registered AS (
                SELECT DISTINCT ON (trim(v.vendor_id), v.branch_id)
                       trim(v.vendor_id) AS code, v.vendor AS name, coalesce(b.branch, v.branch_id) AS branch,
                       v.contact, v.email, v.address, v.status, v.payment_terms, v.id, v.mode_of_payment, v.sales_person, v.xmin::text AS version
                FROM codenect.vendor v
                LEFT JOIN codenect.branches b ON b.account_id = v.account_id AND b.branch_id = v.branch_id
                WHERE v.account_id = @account
                ORDER BY trim(v.vendor_id), v.branch_id, v.id DESC
            ), linked AS (
                SELECT trim(vendor_code) AS code, vendor AS name
                FROM codenect.admin_inventory_file WHERE account_id = @account
                UNION ALL
                SELECT trim(vendor_code), vendor_name FROM codenect.sto_data WHERE account_id = @account
            ), fallback AS (
                SELECT l.code, max(l.name) AS name
                FROM linked l
                WHERE nullif(l.code, '') IS NOT NULL AND NOT EXISTS (SELECT 1 FROM registered r WHERE r.code = l.code)
                GROUP BY l.code
            )
            SELECT code, name, branch, contact, email, address, status, payment_terms, id, mode_of_payment, sales_person, version FROM registered
            UNION ALL
            SELECT f.code, coalesce(a.vendor, f.name, f.code), NULL, a.contact, a.email, a.address, a.status, NULL, NULL, NULL, a.sales_person, NULL
            FROM fallback f
            LEFT JOIN LATERAL (
                SELECT vendor, contact, email, address, status, sales_person FROM codenect.vendor_account
                WHERE vendor_code = f.code ORDER BY id LIMIT 1
            ) a ON true
            ORDER BY 2, 1, 3", scope);
        await using var reader = await command.ExecuteReaderAsync();
        var vendors = new List<VendorEntry>();
        while (await reader.ReadAsync())
            vendors.Add(new VendorEntry(Read(0), Read(1), Read(2), Read(3), Read(4), Read(5), Read(6), Read(7), reader.IsDBNull(8) ? null : reader.GetInt32(8), Read(9), Read(10), Read(11)));
        return vendors;

        string Read(int index) => reader.IsDBNull(index) ? "" : reader.GetString(index);
    }

    public async Task<string?> LinkVendorAsync(string code, string branchId)
    {
        var scope = await GetAccountScopeAsync();
        code = code.Trim();
        if (code.Length is 0 or > 10 || string.IsNullOrWhiteSpace(branchId))
            return "Enter an existing Vendor ID and select a branch.";

        await using var context = await _dbFactory.CreateDbContextAsync();
        await using var transaction = await context.Database.BeginTransactionAsync();
        var connection = context.Database.GetDbConnection();

        await using var gate = Command(connection, @"
            SELECT pg_advisory_xact_lock(hashtextextended(
                concat_ws(chr(31), 'branch-vendor', @account, @branch, upper(@code)), 0))", scope);
        gate.Parameters.AddWithValue("branch", branchId);
        gate.Parameters.AddWithValue("code", code);
        await gate.ExecuteNonQueryAsync();

        await using var command = Command(connection, @"
            WITH candidates AS (
                SELECT vendor_code, vendor, logo, source_type, contact, email, tin, address, dti_reg_number, sales_person
                FROM codenect.vendor_account WHERE upper(trim(vendor_code)) = upper(@code)
            )
            INSERT INTO codenect.vendor
                (account_id, branch_id, vendor_id, vendor, logo, source_type,
                 contact, email, tin, address, dti_reg_number, sales_person, date_registered, status)
            SELECT b.account_id, b.branch_id, trim(a.vendor_code), a.vendor, a.logo, a.source_type,
                   a.contact, a.email, a.tin, a.address, a.dti_reg_number, a.sales_person, CURRENT_DATE, 'ACTIVE'
            FROM codenect.branches b CROSS JOIN candidates a
            WHERE b.account_id = @account AND b.branch_id = @branch
                AND (SELECT count(*) FROM candidates) = 1
                AND NOT EXISTS (
                    SELECT 1 FROM codenect.vendor v WHERE v.account_id = b.account_id
                      AND v.branch_id = b.branch_id AND upper(trim(v.vendor_id)) = upper(@code)
                )", scope);
        command.Parameters.AddWithValue("branch", branchId);
        command.Parameters.AddWithValue("code", code);
        if (await command.ExecuteNonQueryAsync() == 0)
            return "The Vendor ID or branch could not be matched, or this vendor is already linked to the branch.";

        await transaction.CommitAsync();
        return null;
    }

    public async Task<List<VendorProduct>> GetVendorProductsAsync(string code)
    {
        var scope = await GetAccountScopeAsync();
        await using var context = await _dbFactory.CreateDbContextAsync();
        await context.Database.OpenConnectionAsync();
        await using var command = Command(context.Database.GetDbConnection(), @"
            SELECT trim(p.barcode), coalesce(p.descriptions, ''), coalesce(p.brand, ''), coalesce(p.category, ''),
                   coalesce(p.size, ''), coalesce(p.unit, ''), p.available, coalesce(p.availability, ''), p.price
            FROM codenect.vendor_products p
            WHERE p.vendor_code = @code AND (
                EXISTS (SELECT 1 FROM codenect.vendor WHERE account_id = @account AND trim(vendor_id) = @code)
                OR EXISTS (SELECT 1 FROM codenect.admin_inventory_file WHERE account_id = @account AND trim(vendor_code) = @code)
                OR EXISTS (SELECT 1 FROM codenect.sto_data WHERE account_id = @account AND trim(vendor_code) = @code)
            )
            ORDER BY p.descriptions, p.id", scope);
        command.Parameters.AddWithValue("code", code);
        await using var reader = await command.ExecuteReaderAsync();
        var products = new List<VendorProduct>();
        while (await reader.ReadAsync())
            products.Add(new VendorProduct(reader.GetString(0), reader.GetString(1), reader.GetString(2), reader.GetString(3),
                reader.GetString(4), reader.GetString(5), reader.IsDBNull(6) ? null : reader.GetInt32(6),
                reader.GetString(7), reader.IsDBNull(8) ? null : reader.GetDecimal(8)));
        return products;
    }

    public async Task<string?> UpdateVendorAsync(VendorEntry vendor)
    {
        var scope = await GetAccountScopeAsync();
        if (vendor.Id is not int id)
            return "Link this vendor to a branch before editing its information.";

        var values = new (string Key, string Value, int Limit)[]
        {
            ("contact", vendor.Contact.Trim(), 100), ("email", vendor.Email.Trim(), 150),
            ("address", vendor.Address.Trim(), 500), ("salesPerson", vendor.SalesPerson.Trim(), 100),
            ("method", vendor.PaymentMethod.Trim(), 50), ("terms", vendor.PaymentTerms.Trim(), 100)
        };
        if (values.Any(field => field.Value.Length > field.Limit))
            return "One or more vendor fields exceed the allowed length.";

        await using var context = await _dbFactory.CreateDbContextAsync();
        await context.Database.OpenConnectionAsync();
        await using var command = Command(context.Database.GetDbConnection(), @"
            UPDATE codenect.vendor
            SET contact = nullif(@contact, ''), email = nullif(@email, ''), address = nullif(@address, ''),
                sales_person = nullif(@salesPerson, ''), mode_of_payment = nullif(@method, ''), payment_terms = nullif(@terms, '')
            WHERE account_id = @account AND id = @id AND xmin::text = @version", scope);
        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("version", vendor.Version);
        foreach (var field in values)
            command.Parameters.AddWithValue(field.Key, field.Value);
        if (await command.ExecuteNonQueryAsync() != 1)
            return "This branch vendor changed or is unavailable. Reopen it and try again.";

        return null;
    }
}
