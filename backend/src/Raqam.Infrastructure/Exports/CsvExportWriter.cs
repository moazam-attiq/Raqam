using System.Globalization;
using System.Text;
using Raqam.Application.Exports;

namespace Raqam.Infrastructure.Exports;

/// <summary>RFC-style quoted comma-separated records, UTF-8 BOM for spreadsheet readers.
/// Text is treated as data, never a formula; decimal and integer values remain numeric.</summary>
public static class CsvExportWriter
{
    public static byte[] Write(ExportTable table)
    {
        using var stream = new MemoryStream();
        using (var writer = new StreamWriter(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true), leaveOpen: true))
        {
            writer.NewLine = "\r\n";
            writer.WriteLine(string.Join(",", table.Headings.Select(QuoteText)));
            foreach (var row in table.Rows)
                writer.WriteLine(string.Join(",", row.Select(Cell)));
        }
        return stream.ToArray();
    }

    private static string Cell(object? cell) => cell switch
    {
        null => QuoteText(""),
        string text => QuoteText(text),
        decimal number => number.ToString("0.00", CultureInfo.InvariantCulture),
        int number => number.ToString(CultureInfo.InvariantCulture),
        DateOnly date => QuoteText(date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)),
        _ => throw new InvalidOperationException("Unsupported export cell type."),
    };

    private static string QuoteText(string value)
    {
        // Leading whitespace, controls and Unicode formatting can conceal formula prefixes.
        // Neutralize spreadsheet formula triggers before escaping quotes and delimiters.
        var start = 0;
        var leadingControl = false;
        while (start < value.Length && (char.IsWhiteSpace(value[start]) || char.IsControl(value[start])
            || char.GetUnicodeCategory(value[start]) == UnicodeCategory.Format))
        {
            leadingControl |= char.IsControl(value[start]);
            start++;
        }
        if (leadingControl || (start < value.Length && "=+-@＝＋－＠".Contains(value[start])))
            value = "'" + value;
        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }
}
