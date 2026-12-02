using System.Globalization;

namespace CodeNect.Admin.Web.Services;

internal static class ReportCsv
{
    public static Task WriteRowAsync(TextWriter writer, CancellationToken cancellationToken, params object?[] cells) =>
        writer.WriteLineAsync(string.Join(",", cells.Select(FormatCell)).AsMemory(), cancellationToken);

    private static string FormatCell(object? value) => value switch
    {
        null => "",
        DateOnly date => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        DateTime date => date.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
        string text => QuoteText(text),
        IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
        _ => QuoteText(value.ToString() ?? "")
    };

    private static string QuoteText(string text)
    {
        var trimmed = text.TrimStart();
        // Quoting a CSV field does not stop a spreadsheet from evaluating a formula in it.
        if ((text.Length != 0 && text[0] is '\t' or '\r' or '\n') ||
            (trimmed.Length != 0 && trimmed[0] is '=' or '+' or '-' or '@' or '＝' or '＋' or '－' or '＠'))
            text = "'" + text;

        return "\"" + text.Replace("\"", "\"\"") + "\"";
    }
}
