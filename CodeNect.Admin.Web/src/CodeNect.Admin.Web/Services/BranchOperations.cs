using System.Data;
using System.Globalization;
using System.Runtime.CompilerServices;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using NpgsqlTypes;

namespace CodeNect.Admin.Web.Services;

public record ReportType(string Name, string Label, bool IsSnapshot);
public record ReportCardCounts(IReadOnlyDictionary<string, long> Reports, long StockItems, long OutOfStockItems);
public record ReportEdit(string Label, string Value, int MaxLength, bool IsDate = false);
public record OperationRow(string Id, string Reference, string Branch, DateTime? Date, string PreparedBy,
    string Status, decimal? Total, string? EditValue);
public record ReportDetail(OperationRow Header, IReadOnlyList<Dictionary<string, string>> Lines, ReportEdit? Edit);
public record StockRow(string Branch, string Barcode, string Description, string Category, int Quantity, decimal? Price);

public partial class AdminService
{
    // SQL identifiers and expressions come only from these definitions. Filter values are parameters.
    private sealed record Report(string Label, string Header, string? Lines = null,
        string? EditLabel = null, string? Update = null, int MaxLength = 255, bool IsDate = false, bool IsSnapshot = false);

    private static readonly Dictionary<string, Report> Reports = new()
    {
        ["purchase"] = new("Purchase Orders",
            @"SELECT id::text, trim(po_number), branch_id, request_date, prepared_by, trim(status), total, trim(dr)
              FROM codenect.sto_data WHERE account_id = @account",
            @"SELECT trim(barcode) AS barcode, descriptions, order_qty, price AS purchase_price, received_pieces, expiry_date, total, status
              FROM codenect.stock_ordering WHERE account_id = @account AND branch_id = @branch AND trim(po_number) = @reference ORDER BY id",
            "Delivery receipt", "UPDATE codenect.sto_data SET dr = @value WHERE account_id = @account AND id::text = @id AND trim(dr) IS NOT DISTINCT FROM @original", 20),
        ["inventory"] = new("Inventory / Physical Count (PCOUNT)",
            @"SELECT id::text, transaction_id, trim(branch_id), report_date, prepared_by, trim(status), total, to_char(report_date, 'YYYY-MM-DD')
              FROM codenect.inv_data WHERE account_id = @account",
            @"SELECT barcode, descriptions, previous_qty, quantity, variance, loss_value, price, total
              FROM codenect.inv_information WHERE account_id = @account AND trim(branch_id) = @branch AND transaction_id = @reference ORDER BY id",
            "Report date", @"UPDATE codenect.inv_data SET report_date = @value + coalesce(report_date::time, time '00:00')
              WHERE account_id = @account AND id::text = @id AND to_char(report_date,'YYYY-MM-DD') IS NOT DISTINCT FROM @original", IsDate: true),
        ["transfer"] = new("Stock Transfers",
            @"SELECT str_number, str_number, from_branch_id, transfer_date, prepared_by, status, total_amount, remarks
              FROM codenect.transfer_data WHERE account_id = @account",
            @"SELECT trim(s.barcode) AS barcode, s.descriptions, s.order_qty, s.stock_in, s.stock_out, s.price, s.total,
                     t.from_branch, t.to_branch, s.remarks
              FROM codenect.stock_transfer s JOIN codenect.transfer_data t ON t.str_number = trim(s.str_number)
              WHERE t.account_id = @account AND t.str_number = @reference ORDER BY s.id",
            "Transfer remarks", "UPDATE codenect.transfer_data SET remarks = @value WHERE account_id = @account AND str_number = @id AND remarks IS NOT DISTINCT FROM @original"),
        ["returns"] = new("Returns to Vendor",
            @"SELECT r.id::text, trim(r.po_number), r.branch_id, d.request_date, d.prepared_by, r.status, r.total, r.remarks
              FROM codenect.rtv_information r LEFT JOIN LATERAL (
                SELECT request_date, prepared_by FROM codenect.rtv_data WHERE trim(transaction_id) = trim(r.po_number) ORDER BY id LIMIT 1
              ) d ON true WHERE r.account_id = @account",
            @"SELECT trim(barcode) AS barcode, descriptions, vendor_name, order_qty, return_item, price, total, remarks
              FROM codenect.rtv_information WHERE account_id = @account AND id::text = @id",
            "Return remarks", "UPDATE codenect.rtv_information SET remarks = @value WHERE account_id = @account AND id::text = @id AND remarks IS NOT DISTINCT FROM @original"),
        ["expiry"] = new("Near Expiry and Expired Stock",
            @"SELECT id::text, trim(po_number), branch_id, expiry_date::timestamp, vendor_name,
                     CASE WHEN expiry_date < (CURRENT_TIMESTAMP AT TIME ZONE 'Asia/Manila')::date THEN 'Expired' ELSE 'Near expiry' END, total, to_char(expiry_date, 'YYYY-MM-DD')
              FROM codenect.stock_ordering WHERE account_id = @account AND status = 'Received' AND expiry_date <= (CURRENT_TIMESTAMP AT TIME ZONE 'Asia/Manila')::date + 30",
            @"SELECT trim(barcode) AS barcode, descriptions, vendor_name, stock_in, received_pieces, expiry_date
              FROM codenect.stock_ordering WHERE account_id = @account AND id::text = @id",
            "Expiry date", @"UPDATE codenect.stock_ordering SET expiry_date = @value WHERE account_id = @account
              AND id::text = @id AND status = 'Received' AND to_char(expiry_date, 'YYYY-MM-DD') IS NOT DISTINCT FROM @original", IsDate: true, IsSnapshot: true),
        ["expired-reports"] = new("Expiry Reports",
            @"SELECT id::text, transaction_id, trim(branch_id), report_date, prepared_by, status, total, to_char(report_date, 'YYYY-MM-DD')
              FROM codenect.expry_data WHERE account_id = @account",
            @"SELECT barcode, descriptions, qty, expry_date, days_remaining, status, price, total
              FROM codenect.expry_information WHERE account_id = @account AND branch_id = @branch AND transaction_id = @reference ORDER BY id",
            "Report date", @"UPDATE codenect.expry_data SET report_date = @value + coalesce(report_date::time, time '00:00')
              WHERE account_id = @account AND id::text = @id AND to_char(report_date, 'YYYY-MM-DD') IS NOT DISTINCT FROM @original", IsDate: true),
        ["damaged"] = new("Bad Orders",
            @"SELECT id::text, trim(transaction_id), trim(branch_id), report_date, prepared_by, trim(status), total, to_char(report_date, 'YYYY-MM-DD')
              FROM codenect.bad_order_data WHERE account_id = @account",
            @"SELECT barcode, descriptions, qty, damage_type, difference, price, total
              FROM codenect.bad_order_information WHERE account_id = @account AND branch_id = @branch AND transaction_id = @reference ORDER BY id",
            "Report date", @"UPDATE codenect.bad_order_data SET report_date = @value + coalesce(report_date::time, time '00:00')
              WHERE account_id = @account AND id::text = @id AND to_char(report_date, 'YYYY-MM-DD') IS NOT DISTINCT FROM @original", IsDate: true),
        ["sales"] = new("Daily Sales Summaries",
            @"SELECT summary_id::text, coalesce(transaction_id, summary_id::text), branch_id, transaction_date::timestamp, cashier_name,
                     'Recorded', total_sales, NULL::text FROM codenect.daily_sales_summary WHERE account_id = @account",
            @"SELECT total_transactions, total_sales, total_cash, total_online FROM codenect.daily_sales_summary
              WHERE account_id = @account AND summary_id::text = @id"),
        ["transactions"] = new("Sales Transactions",
            @"SELECT s.id::text, s.transaction_id, s.branch_id, s.transaction_time, s.user_name, s.status, s.amount_due, s.remarks
              FROM codenect.sales_transactions s JOIN codenect.branches b ON b.branch_id = s.branch_id WHERE b.account_id = @account",
            @"SELECT s.item_count, s.subtotal_amount, s.vat_amount, s.discount_amount, s.amount_due, s.amount_paid, s.payment_method, s.remarks
              FROM codenect.sales_transactions s JOIN codenect.branches b ON b.branch_id = s.branch_id
              WHERE b.account_id = @account AND s.id::text = @id",
            "Transaction remarks", @"UPDATE codenect.sales_transactions s SET remarks = @value FROM codenect.branches b
              WHERE b.account_id = @account AND b.branch_id = s.branch_id AND s.id::text = @id
              AND s.remarks IS NOT DISTINCT FROM @original")
    };

    public IReadOnlyList<ReportType> ReportTypes => AvailableReportTypes;

    private static IReadOnlyList<ReportType> AvailableReportTypes { get; } =
        Reports.Select(entry => new ReportType(entry.Key, entry.Value.Label, entry.Value.IsSnapshot)).ToArray();

    private static string ReportCountSql { get; } = string.Join("\nUNION ALL\n", Reports.Select(entry =>
        // Report keys and sources are defined by this service. The requested day and account are parameters.
        $"SELECT '{entry.Key}', count(*), NULL::bigint {ReportSource(entry.Value)}" +
        (entry.Value.IsSnapshot ? "" : " WHERE r.report_date >= @day AND r.report_date < @day + 1"))) + @"
        UNION ALL
        SELECT NULL::text, count(*), count(*) FILTER (WHERE coalesce(available, 0) <= 0)
        FROM codenect.inventory_information
        WHERE account_id = @account";

    public async Task<ReportCardCounts> GetReportCardCountsAsync(DateOnly day)
    {
        var scope = await GetAccountScopeAsync();
        await using var context = await _dbFactory.CreateDbContextAsync();
        await context.Database.OpenConnectionAsync();
        await using var command = Command(context.Database.GetDbConnection(), ReportCountSql, scope);
        command.Parameters.AddWithValue("day", NpgsqlDbType.Date, day);

        var reports = new Dictionary<string, long>();
        long stockItems = 0;
        long outOfStockItems = 0;
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            if (reader.IsDBNull(0))
            {
                stockItems = reader.GetInt64(1);
                outOfStockItems = reader.GetInt64(2);
            }
            else
            {
                reports.Add(reader.GetString(0), reader.GetInt64(1));
            }
        }

        return new ReportCardCounts(reports, stockItems, outOfStockItems);
    }

    public async Task<List<StockRow>> GetBranchStockAsync(string branch, string search, bool outOfStock, int offset, int limit)
    {
        var rows = new List<StockRow>();
        await foreach (var row in ReadBranchStockAsync(branch, search, outOfStock, offset, limit, default))
            rows.Add(row);
        return rows;
    }

    public IAsyncEnumerable<StockRow> StreamBranchStockAsync(string branch, string search, bool outOfStock,
        CancellationToken cancellationToken) => ReadBranchStockAsync(branch, search, outOfStock, null, null, cancellationToken);

    private async IAsyncEnumerable<StockRow> ReadBranchStockAsync(string branch, string search, bool outOfStock,
        int? offset, int? limit, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var scope = await GetAccountScopeAsync();
        await using var context = await _dbFactory.CreateDbContextAsync(cancellationToken);
        await context.Database.OpenConnectionAsync(cancellationToken);
        const string sql = @"SELECT coalesce(nullif(b.branch, ''), i.branch_id), i.barcode, coalesce(i.descriptions, ''),
                   coalesce(i.category, ''), coalesce(i.available, 0), i.price
            FROM codenect.inventory_information i
            LEFT JOIN codenect.branches b ON b.account_id = i.account_id AND b.branch_id = i.branch_id
            WHERE i.account_id = @account AND (@branch = '' OR i.branch_id = @branch)
              AND (NOT @outOfStock OR coalesce(i.available, 0) <= 0)
              AND (@search = '' OR strpos(lower(coalesce(i.descriptions, '')), lower(@search)) > 0
                   OR strpos(lower(i.barcode), lower(@search)) > 0 OR strpos(lower(coalesce(i.sku, '')), lower(@search)) > 0)
            ORDER BY 1, 3, i.id OFFSET @offset LIMIT @limit";
        await using var command = Command(context.Database.GetDbConnection(), sql, scope);
        command.Parameters.AddWithValue("branch", branch);
        command.Parameters.AddWithValue("search", search);
        command.Parameters.AddWithValue("outOfStock", outOfStock);
        command.Parameters.Add("offset", NpgsqlDbType.Integer).Value = (object?)offset ?? DBNull.Value;
        command.Parameters.Add("limit", NpgsqlDbType.Integer).Value = (object?)limit ?? DBNull.Value;
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            yield return new StockRow(reader.GetString(0), reader.GetString(1), reader.GetString(2), reader.GetString(3),
                reader.GetInt32(4), reader.IsDBNull(5) ? null : reader.GetDecimal(5));
    }

    public async Task<List<OperationRow>> GetOperationReportsAsync(string type, string branch, int offset, int limit,
        DateOnly? from = null, DateOnly? through = null, bool completedOnly = false)
    {
        var rows = new List<OperationRow>();
        await foreach (var row in ReadOperationReportsAsync(type, branch, offset, limit, from, through, completedOnly, default))
            rows.Add(row);
        return rows;
    }

    public IAsyncEnumerable<OperationRow> StreamOperationReportsAsync(string type, string branch, DateOnly? from,
        DateOnly? through, bool completedOnly, CancellationToken cancellationToken) =>
        ReadOperationReportsAsync(type, branch, null, null, from, through, completedOnly, cancellationToken);

    private async IAsyncEnumerable<OperationRow> ReadOperationReportsAsync(string type, string branch, int? offset, int? limit,
        DateOnly? from, DateOnly? through, bool completedOnly, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var scope = await GetAccountScopeAsync();
        await using var context = await _dbFactory.CreateDbContextAsync(cancellationToken);
        await context.Database.OpenConnectionAsync(cancellationToken);
        var branchFilter = type == "transfer"
            ? @"(@branch = '' OR trim(r.branch_id) = @branch OR EXISTS (
                SELECT 1 FROM codenect.transfer_data t
                WHERE t.account_id = @account AND t.str_number = r.id AND t.to_branch_id = @branch))"
            : "(@branch = '' OR trim(r.branch_id) = @branch)";
        var sql = ReportQuery(Reports[type]) + " WHERE " + branchFilter +
            @" AND (@from IS NULL OR r.report_date >= @from)
               AND (@through IS NULL OR r.report_date < @through + 1)
               AND (NOT @completed OR upper(trim(r.status)) = 'COMPLETED')
               ORDER BY r.report_date DESC NULLS LAST, r.id DESC OFFSET @offset LIMIT @limit";
        await using var command = Command(context.Database.GetDbConnection(), sql, scope);
        command.Parameters.AddWithValue("branch", branch);
        command.Parameters.Add("offset", NpgsqlDbType.Integer).Value = (object?)offset ?? DBNull.Value;
        command.Parameters.Add("limit", NpgsqlDbType.Integer).Value = (object?)limit ?? DBNull.Value;
        command.Parameters.Add("from", NpgsqlDbType.Date).Value = (object?)from ?? DBNull.Value;
        command.Parameters.Add("through", NpgsqlDbType.Date).Value = (object?)through ?? DBNull.Value;
        command.Parameters.AddWithValue("completed", type == "transactions" && completedOnly);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            yield return ReadReport(reader);
    }

    public async Task<ReportDetail?> GetOperationReportAsync(string type, string id)
    {
        var scope = await GetAccountScopeAsync();
        var report = Reports[type];
        await using var context = await _dbFactory.CreateDbContextAsync();
        await context.Database.OpenConnectionAsync();
        var connection = context.Database.GetDbConnection();
        await using var command = Command(connection, ReportQuery(report) + " WHERE r.id = @id", scope);
        command.Parameters.AddWithValue("id", id);
        await using var reader = await command.ExecuteReaderAsync();
        if (!await reader.ReadAsync()) return null;
        var header = ReadReport(reader);
        var branch = reader.IsDBNull(8) ? "" : reader.GetString(8);
        await reader.CloseAsync();

        var lines = new List<Dictionary<string, string>>();
        if (report.Lines is not null)
        {
            await using var detail = Command(connection, report.Lines, scope);
            detail.Parameters.AddWithValue("id", id);
            detail.Parameters.AddWithValue("branch", branch);
            detail.Parameters.AddWithValue("reference", header.Reference);
            await using var items = await detail.ExecuteReaderAsync();
            while (await items.ReadAsync())
            {
                var values = new Dictionary<string, string>();
                for (var index = 0; index < items.FieldCount; index++)
                    values.Add(items.GetName(index).Replace('_', ' '), Display(items.GetValue(index)));
                lines.Add(values);
            }
        }
        var edit = report.EditLabel is null ? null : new ReportEdit(report.EditLabel, header.EditValue ?? "", report.MaxLength, report.IsDate);
        return new ReportDetail(header, lines, edit);
    }

    public async Task<bool> UpdateOperationReportAsync(string type, string id, string value, string? original)
    {
        var scope = await GetAccountScopeAsync();
        var report = Reports[type];
        if (report.Update is null) return false;
        value = value.Trim();
        DateOnly date = default;
        if (report.IsDate && !DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date))
            throw new ArgumentException("Enter a valid date.");
        if (!report.IsDate && value.Length > report.MaxLength)
            throw new ArgumentException($"Enter no more than {report.MaxLength} characters.");

        await using var context = await _dbFactory.CreateDbContextAsync();
        await context.Database.OpenConnectionAsync();
        await using var command = Command(context.Database.GetDbConnection(), report.Update, scope);
        command.Parameters.AddWithValue("id", id);
        command.Parameters.Add("original", NpgsqlDbType.Text).Value = (object?)original ?? DBNull.Value;
        command.Parameters.Add("value", report.IsDate ? NpgsqlDbType.Date : NpgsqlDbType.Text).Value =
            report.IsDate ? (object)date : value.Length == 0 ? DBNull.Value : value;
        return await command.ExecuteNonQueryAsync() == 1;
    }

    private static NpgsqlCommand Command(System.Data.Common.DbConnection connection, string sql, string scope)
    {
        var command = new NpgsqlCommand(sql, (NpgsqlConnection)connection);
        command.Parameters.AddWithValue("account", scope);
        return command;
    }

    private static string ReportSource(Report report) =>
        "FROM (" + report.Header + ") AS r(id, reference, branch_id, report_date, preparer, status, total, edit_value)";

    private static string ReportQuery(Report report) =>
        @"SELECT r.id, r.reference, coalesce(nullif(b.branch, ''), trim(r.branch_id), ''), r.report_date,
            coalesce(u.full_name, trim(r.preparer), ''), coalesce(r.status, ''), r.total, r.edit_value, trim(r.branch_id)
          " + ReportSource(report) + @"
          LEFT JOIN codenect.branches b ON b.account_id = @account AND b.branch_id = trim(r.branch_id)
          LEFT JOIN LATERAL (
              SELECT nullif(trim(full_name), '') AS full_name FROM codenect.user_accounts
              WHERE account_id = @account AND username = trim(r.preparer)
              ORDER BY (branch_id = trim(r.branch_id)) DESC NULLS LAST, id LIMIT 1
          ) u ON true";

    private static OperationRow ReadReport(IDataRecord reader) =>
        new(reader.GetString(0), reader.IsDBNull(1) ? "—" : reader.GetString(1), reader.GetString(2),
            reader.IsDBNull(3) ? null : reader.GetDateTime(3), reader.GetString(4), reader.GetString(5),
            reader.IsDBNull(6) ? null : reader.GetDecimal(6), reader.IsDBNull(7) ? null : reader.GetString(7));

    private static string Display(object value) => value switch
    {
        DBNull => "—",
        DateTime date => date.ToString("yyyy-MM-dd"),
        decimal amount => amount.ToString("N2"),
        _ => Convert.ToString(value, CultureInfo.CurrentCulture) ?? "—"
    };
}