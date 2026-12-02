using System.Globalization;
using System.Text;
using CodeNect.Admin.Web.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CodeNect.Admin.Web.Pages;

[Authorize(AuthenticationSchemes = CookieAuthenticationDefaults.AuthenticationScheme)]
public sealed class DownloadReportModel : PageModel
{
    private static readonly string[] ReportColumns = { "Reference", "Branch", "Date", "Prepared by", "Status", "Total" };
    private readonly IAdminService _reports;
    private readonly AuthenticationStateProvider _authentication;

    public DownloadReportModel(IAdminService reports, AuthenticationStateProvider authentication)
    {
        _reports = reports;
        _authentication = authentication;
    }

    public async Task<IActionResult> OnGetAsync(string? kind, string? type, string? id, string? branch,
        string? from, string? through, string? search, bool completed, bool outOfStock, CancellationToken cancellationToken)
    {
        if (!User.HasClaim(claim => claim.Type == LoginModel.AccountClaim && !string.IsNullOrWhiteSpace(claim.Value)))
            return Forbid();

        if (!ModelState.IsValid || !TryReadDate(from, out var start) || !TryReadDate(through, out var end) || start > end)
            return BadRequest("Select a valid report date range.");

        // The request and Blazor circuit share the same account-scoped report service.
        ((IHostEnvironmentAuthenticationStateProvider)_authentication)
            .SetAuthenticationState(Task.FromResult(new AuthenticationState(User)));

        var branchId = branch ?? "";
        switch (kind)
        {
            case "stock":
                return await DownloadCsvAsync(outOfStock ? "out-of-stock.csv" : "branch-stock.csv", async writer =>
                {
                    await ReportCsv.WriteRowAsync(writer, cancellationToken, "Branch", "Product", "Barcode", "Category", "Quantity", "Availability", "Price");
                    await foreach (var row in _reports.StreamBranchStockAsync(branchId, search ?? "", outOfStock, cancellationToken))
                    {
                        await ReportCsv.WriteRowAsync(writer, cancellationToken, row.Branch, row.Description, row.Barcode, row.Category,
                            row.Quantity, row.Quantity > 0 ? "Available" : "Out of stock", row.Price);
                    }
                });
            case "sales":
                var overview = await _reports.GetSalesOverviewAsync(branchId, start, end);
                return await DownloadCsvAsync("sales-overview.csv", async writer =>
                {
                    await ReportCsv.WriteRowAsync(writer, cancellationToken, "Summary", "Branch", "Date", "From", "Through", "Completed transactions", "Items sold", "Net sales", "Discounts");
                    foreach (var row in overview.Branches)
                        await ReportCsv.WriteRowAsync(writer, cancellationToken, "Branch", row.Branch, null, start, end, row.Transactions, row.Items, row.Sales, row.Discounts);
                    foreach (var row in overview.Days)
                        await ReportCsv.WriteRowAsync(writer, cancellationToken, "Daily", null, DateOnly.FromDateTime(row.Date), start, end, row.Transactions, null, row.Sales, null);
                });
            case "operations" when type is not null && _reports.ReportTypes.Any(report => report.Name == type):
                if (!string.IsNullOrEmpty(id))
                {
                    var detail = await _reports.GetOperationReportAsync(type, id);
                    if (detail is null)
                        return NotFound();
                    return await DownloadCsvAsync($"{type}-detail.csv", writer => WriteDetailAsync(writer, detail, cancellationToken));
                }
                return await DownloadCsvAsync($"{type}-reports.csv", async writer =>
                {
                    await ReportCsv.WriteRowAsync(writer, cancellationToken, ReportColumns);
                    await foreach (var row in _reports.StreamOperationReportsAsync(type, branchId, start, end, completed, cancellationToken))
                        await ReportCsv.WriteRowAsync(writer, cancellationToken, ReportFields(row));
                });
            default:
                return NotFound();
        }
    }

    private async Task<IActionResult> DownloadCsvAsync(string filename, Func<TextWriter, Task> write)
    {
        Response.ContentType = "text/csv; charset=utf-8";
        Response.Headers["Content-Disposition"] = $"attachment; filename=\"{filename}\"";
        Response.Headers["Cache-Control"] = "no-store";
        await using var writer = new StreamWriter(Response.Body, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true), leaveOpen: true)
        {
            NewLine = "\r\n"
        };
        await write(writer);
        return new EmptyResult();
    }

    private static async Task WriteDetailAsync(TextWriter writer, ReportDetail detail, CancellationToken cancellationToken)
    {
        var columns = detail.Lines.SelectMany(line => line.Keys).Distinct().ToArray();
        var headerFields = ReportFields(detail.Header);
        var headers = ReportColumns.AsEnumerable();
        if (detail.Edit is ReportEdit edit)
        {
            headers = headers.Append(edit.Label);
            headerFields = headerFields.Append(edit.Value).ToArray();
        }
        await ReportCsv.WriteRowAsync(writer, cancellationToken, headers.Concat(columns).ToArray());
        if (detail.Lines.Count == 0)
        {
            await ReportCsv.WriteRowAsync(writer, cancellationToken, headerFields);
            return;
        }
        foreach (var line in detail.Lines)
            await ReportCsv.WriteRowAsync(writer, cancellationToken, headerFields.Concat(columns.Select(column => line.GetValueOrDefault(column))).ToArray());
    }

    private static object?[] ReportFields(OperationRow row) =>
        new object?[] { row.Reference, row.Branch, row.Date, row.PreparedBy, row.Status, row.Total };

    private static bool TryReadDate(string? value, out DateOnly? date)
    {
        date = null;
        if (string.IsNullOrEmpty(value))
            return true;
        if (!DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
            return false;
        date = parsed;
        return true;
    }
}
