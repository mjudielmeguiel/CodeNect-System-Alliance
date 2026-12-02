using Microsoft.EntityFrameworkCore;
using NpgsqlTypes;

namespace CodeNect.Admin.Web.Services;

public sealed record BranchSalesRow(string BranchId, string Branch, long Transactions, long Items, decimal Sales, decimal Discounts);
public sealed record DailySalesRow(DateTime Date, long Transactions, decimal Sales);
public sealed record SalesOverview(IReadOnlyList<BranchSalesRow> Branches, IReadOnlyList<DailySalesRow> Days);

public partial class AdminService
{
    public async Task<SalesOverview> GetSalesOverviewAsync(string branch, DateOnly? from, DateOnly? through)
    {
        var scope = await GetAccountScopeAsync();
        await using var context = await _dbFactory.CreateDbContextAsync();
        await context.Database.OpenConnectionAsync();
        await using var command = Command(context.Database.GetDbConnection(), @"
            WITH account_branches AS (
                SELECT branch_id, branch FROM codenect.branches
                WHERE account_id = @account AND (@branch = '' OR branch_id = @branch)
            ), sales AS (
                SELECT s.branch_id, s.transaction_date, s.item_count, s.amount_due, s.discount_amount
                FROM codenect.sales_transactions s JOIN account_branches b USING (branch_id)
                WHERE upper(trim(s.status)) = 'COMPLETED'
                  AND (@from IS NULL OR s.transaction_date >= @from)
                  AND (@through IS NULL OR s.transaction_date <= @through)
            ), branch_totals AS (
                SELECT branch_id, count(*) AS transactions, sum(item_count) AS items,
                       sum(amount_due) AS sales, sum(discount_amount) AS discounts
                FROM sales GROUP BY branch_id
            ), daily AS (
                SELECT transaction_date, count(*) AS transactions, sum(amount_due) AS sales
                FROM sales GROUP BY transaction_date ORDER BY transaction_date DESC LIMIT 14
            )
            SELECT b.branch_id, b.branch, NULL::date, coalesce(t.transactions, 0), coalesce(t.items, 0),
                   coalesce(t.sales, 0), coalesce(t.discounts, 0)
            FROM account_branches b LEFT JOIN branch_totals t USING (branch_id)
            UNION ALL
            SELECT NULL, NULL, transaction_date, transactions, 0, sales, 0 FROM daily
            ORDER BY 2 NULLS LAST, 3", scope);
        command.Parameters.AddWithValue("branch", branch);
        command.Parameters.Add("from", NpgsqlDbType.Date).Value = (object?)from ?? DBNull.Value;
        command.Parameters.Add("through", NpgsqlDbType.Date).Value = (object?)through ?? DBNull.Value;
        await using var reader = await command.ExecuteReaderAsync();
        var branches = new List<BranchSalesRow>();
        var days = new List<DailySalesRow>();
        while (await reader.ReadAsync())
        {
            if (reader.IsDBNull(2))
                branches.Add(new BranchSalesRow(reader.GetString(0), reader.GetString(1), reader.GetInt64(3),
                    reader.GetInt64(4), reader.GetDecimal(5), reader.GetDecimal(6)));
            else
                days.Add(new DailySalesRow(reader.GetDateTime(2), reader.GetInt64(3), reader.GetDecimal(5)));
        }
        return new SalesOverview(branches, days);
    }
}