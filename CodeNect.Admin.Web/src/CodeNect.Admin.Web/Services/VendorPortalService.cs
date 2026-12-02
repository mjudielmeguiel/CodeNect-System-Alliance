using System.ComponentModel.DataAnnotations;
using System.Data.Common;
using System.Security.Cryptography;
using System.Text;
using CodeNect.Admin.Web.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using NpgsqlTypes;

namespace CodeNect.Admin.Web.Services;

public sealed record VendorIdentity(int Id, string Code, string Name);
public sealed record VendorOrder(int Id, string Number, string Branch, string Status, DateTime? Date, decimal? Total);
public sealed record VendorOrderItem(string Barcode, string Product, int? Cases, decimal? CaseCost, decimal? Total);

public sealed class VendorCatalogItem : IValidatableObject
{
    public int Id { get; set; }
    [Required, StringLength(15)] public string Barcode { get; set; } = "";
    [Required, StringLength(255)] public string Description { get; set; } = "";
    [StringLength(255)] public string? Brand { get; set; }
    [StringLength(255)] public string? Category { get; set; }
    [StringLength(20)] public string? Size { get; set; }
    [Required, Range(1, int.MaxValue)] public int? PiecesPerCase { get; set; }
    [Required, Range(typeof(decimal), "0", "99999999.99")] public decimal? CaseCost { get; set; }
    [Required, Range(0, int.MaxValue)] public int? Quantity { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (CaseCost is decimal cost && decimal.Round(cost, 2) != cost)
            yield return new ValidationResult("Enter a case cost with up to two decimal places.", new[] { nameof(CaseCost) });
    }
}

public sealed class VendorPortalService
{
    public const string Scheme = "CodeNectVendor";
    public const string Policy = "VendorPortal";
    public const string VendorCodeClaim = "vendor_code";

    private readonly IDbContextFactory<ApplicationDbContext> _factory;

    public VendorPortalService(IDbContextFactory<ApplicationDbContext> factory) => _factory = factory;

    public async Task<VendorIdentity?> SignInAsync(string username, string password)
    {
        await using var db = await _factory.CreateDbContextAsync();
        await using var transaction = await db.Database.BeginTransactionAsync();
        var connection = db.Database.GetDbConnection();
        await using var lookup = Sql(connection, @"
            SELECT id, trim(vendor_code), vendor, password, status, login_attempts
            FROM codenect.vendor_account a
            WHERE lower(trim(username)) = lower(@username)
              AND (SELECT count(*) FROM codenect.vendor_account b WHERE trim(b.vendor_code) = trim(a.vendor_code)) = 1
            ORDER BY id LIMIT 2 FOR UPDATE");
        lookup.Parameters.AddWithValue("username", username.Trim());
        VendorIdentity identity;
        string stored;
        int attempts;
        await using (var reader = await lookup.ExecuteReaderAsync())
        {
            if (!await reader.ReadAsync() || reader.IsDBNull(3) ||
                string.Equals(Text(reader, 4).Trim(), "LOCKED", StringComparison.OrdinalIgnoreCase))
                return null;
            identity = new VendorIdentity(reader.GetInt32(0), Text(reader, 1), Text(reader, 2));
            stored = Text(reader, 3);
            attempts = reader.GetInt32(5);
            if (identity.Code.Length == 0 || await reader.ReadAsync()) return null;
        }

        if (Encoding.UTF8.GetByteCount(password) > 72) return null;
        var hashed = stored.StartsWith("$2", StringComparison.Ordinal);
        var accepted = hashed
            ? BCrypt.Net.BCrypt.Verify(password, stored)
            : CryptographicOperations.FixedTimeEquals(SHA256.HashData(Encoding.UTF8.GetBytes(password)),
                SHA256.HashData(Encoding.UTF8.GetBytes(stored)));

        await using var update = Sql(connection, @"
            UPDATE codenect.vendor_account SET login_attempts = @attempts,
                status = CASE WHEN @attempts >= 3 THEN 'LOCKED' ELSE status END,
                password = coalesce(@hash, password)
            WHERE id = @id");
        update.Parameters.AddWithValue("id", identity.Id);
        update.Parameters.AddWithValue("attempts", accepted ? 0 : Math.Min(attempts, 3) + 1);
        update.Parameters.Add("hash", NpgsqlDbType.Text).Value =
            accepted && !hashed ? BCrypt.Net.BCrypt.HashPassword(password) : DBNull.Value;
        await update.ExecuteNonQueryAsync();
        await transaction.CommitAsync();
        return accepted ? identity : null;
    }

    public async Task<List<VendorCatalogItem>> GetCatalogAsync(string code, int? id = null)
    {
        await using var db = await _factory.CreateDbContextAsync();
        await db.Database.OpenConnectionAsync();
        await using var command = VendorSql(db.Database.GetDbConnection(), @"
            SELECT id, trim(barcode), descriptions, brand, category, size, unit, price, available
            FROM codenect.vendor_products WHERE vendor_code = @code AND (@id IS NULL OR id = @id)
            ORDER BY descriptions, id", code);
        command.Parameters.Add("id", NpgsqlDbType.Integer).Value = (object?)id ?? DBNull.Value;
        await using var reader = await command.ExecuteReaderAsync();
        var items = new List<VendorCatalogItem>();
        while (await reader.ReadAsync())
        {
            items.Add(new VendorCatalogItem
            {
                Id = reader.GetInt32(0), Barcode = Text(reader, 1), Description = Text(reader, 2),
                Brand = Text(reader, 3), Category = Text(reader, 4), Size = Text(reader, 5),
                PiecesPerCase = int.TryParse(Text(reader, 6), out var pieces) && pieces > 0 ? pieces : null,
                CaseCost = reader.IsDBNull(7) ? null : reader.GetDecimal(7),
                Quantity = reader.IsDBNull(8) ? null : reader.GetInt32(8)
            });
        }
        return items;
    }

    public async Task<string?> SaveCatalogItemAsync(string code, string name, int? id, VendorCatalogItem item)
    {
        item.Barcode = item.Barcode.Trim();
        item.Description = item.Description.Trim();
        var results = new List<ValidationResult>();
        if (!Validator.TryValidateObject(item, new ValidationContext(item), results, true))
            return results[0].ErrorMessage;

        await using var db = await _factory.CreateDbContextAsync();
        await using var transaction = await db.Database.BeginTransactionAsync();
        var connection = db.Database.GetDbConnection();
        await using var gate = VendorSql(connection, @"
            SELECT pg_advisory_xact_lock(hashtextextended(concat_ws(chr(31), 'vendor-catalog', @code, @barcode), 0))", code);
        gate.Parameters.AddWithValue("barcode", item.Barcode);
        await gate.ExecuteNonQueryAsync();

        await using var duplicate = VendorSql(connection, @"
            SELECT EXISTS (SELECT 1 FROM codenect.vendor_products
                           WHERE vendor_code = @code AND trim(barcode) = @barcode AND id <> @id)", code);
        duplicate.Parameters.AddWithValue("barcode", item.Barcode);
        duplicate.Parameters.AddWithValue("id", id ?? 0);
        if (await duplicate.ExecuteScalarAsync() is true) return "That barcode is already in your catalog.";

        var sql = id.HasValue
            ? @"UPDATE codenect.vendor_products SET barcode = @barcode, descriptions = @description, brand = @brand,
                       category = @category, size = @size, unit = @unit, price = @cost, available = @quantity,
                       availability = @availability WHERE id = @id AND vendor_code = @code"
            : @"INSERT INTO codenect.vendor_products
                    (barcode, descriptions, brand, category, size, unit, price, available, availability, vendor_code, vendor, date_added)
                VALUES (@barcode, @description, @brand, @category, @size, @unit, @cost, @quantity, @availability, @code, @name, LOCALTIMESTAMP)";
        await using var command = VendorSql(connection, sql, code);
        command.Parameters.AddWithValue("id", id ?? 0);
        command.Parameters.AddWithValue("name", name);
        command.Parameters.AddWithValue("barcode", item.Barcode);
        command.Parameters.AddWithValue("description", item.Description);
        command.Parameters.AddWithValue("brand", item.Brand?.Trim() ?? "");
        command.Parameters.AddWithValue("category", item.Category?.Trim() ?? "");
        command.Parameters.AddWithValue("size", item.Size?.Trim() ?? "");
        command.Parameters.AddWithValue("unit", item.PiecesPerCase!.Value.ToString(System.Globalization.CultureInfo.InvariantCulture));
        command.Parameters.AddWithValue("cost", item.CaseCost!.Value);
        command.Parameters.AddWithValue("quantity", item.Quantity!.Value);
        command.Parameters.AddWithValue("availability", item.Quantity > 0 ? "Available" : "Out of Stk");
        if (await command.ExecuteNonQueryAsync() != 1) return "The product could not be found in your catalog.";
        await transaction.CommitAsync();
        return null;
    }

    public async Task<List<VendorOrder>> GetOrdersAsync(string code, int? id = null)
    {
        await using var db = await _factory.CreateDbContextAsync();
        await db.Database.OpenConnectionAsync();
        await using var command = VendorSql(db.Database.GetDbConnection(), @"
            SELECT h.id, trim(h.po_number), coalesce(b.branch, h.branch), trim(h.status), h.request_date, h.total
            FROM codenect.sto_data h
            LEFT JOIN codenect.branches b ON b.account_id = h.account_id AND b.branch_id = h.branch_id
            WHERE h.vendor_code = @code AND (@id IS NULL OR h.id = @id)
            ORDER BY h.request_date DESC NULLS LAST, h.id DESC", code);
        command.Parameters.Add("id", NpgsqlDbType.Integer).Value = (object?)id ?? DBNull.Value;
        await using var reader = await command.ExecuteReaderAsync();
        var orders = new List<VendorOrder>();
        while (await reader.ReadAsync())
            orders.Add(new VendorOrder(reader.GetInt32(0), Text(reader, 1), Text(reader, 2), Text(reader, 3),
                reader.IsDBNull(4) ? null : reader.GetDateTime(4), reader.IsDBNull(5) ? null : reader.GetDecimal(5)));
        return orders;
    }

    public async Task<List<VendorOrderItem>> GetOrderItemsAsync(string code, int id)
    {
        await using var db = await _factory.CreateDbContextAsync();
        await db.Database.OpenConnectionAsync();
        await using var command = VendorSql(db.Database.GetDbConnection(), @"
            SELECT trim(i.barcode), i.descriptions, i.order_qty, i.price, i.total
            FROM codenect.sto_data h
            JOIN codenect.stock_ordering i ON i.account_id = h.account_id AND i.branch_id = h.branch_id
                AND i.po_number = h.po_number AND trim(i.vendor_code) = @code
            WHERE h.vendor_code = @code AND h.id = @id ORDER BY i.id", code);
        command.Parameters.AddWithValue("id", id);
        await using var reader = await command.ExecuteReaderAsync();
        var items = new List<VendorOrderItem>();
        while (await reader.ReadAsync())
            items.Add(new VendorOrderItem(Text(reader, 0), Text(reader, 1), reader.IsDBNull(2) ? null : reader.GetInt32(2),
                reader.IsDBNull(3) ? null : reader.GetDecimal(3), reader.IsDBNull(4) ? null : reader.GetDecimal(4)));
        return items;
    }

    private static NpgsqlCommand VendorSql(DbConnection connection, string sql, string code)
    {
        var command = Sql(connection, sql);
        command.Parameters.AddWithValue("code", code);
        return command;
    }

    private static NpgsqlCommand Sql(DbConnection connection, string sql) => new(sql, (NpgsqlConnection)connection);
    private static string Text(DbDataReader reader, int index) => reader.IsDBNull(index) ? "" : reader.GetString(index);
}