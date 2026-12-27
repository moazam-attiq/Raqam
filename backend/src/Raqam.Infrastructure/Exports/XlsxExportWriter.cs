using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Xml;
using Raqam.Application.Exports;
using Raqam.Domain.Common;

namespace Raqam.Infrastructure.Exports;

/// <summary>
/// Writes one bounded Office Open XML worksheet. No formulas, macros, shared strings,
/// external relationships or executable content. All user-controlled strings are inline text.
/// </summary>
public static class XlsxExportWriter
{
    public const string ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
    private const string Spreadsheet = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private const int MaxRows = 10000;
    // Two decimal digits must survive Excel's 15 significant digit limit.
    private const decimal MaxExactMoney = 9_999_999_999_999.99m;

    private const string ContentTypes = """
        <Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types">
          <Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/>
          <Default Extension="xml" ContentType="application/xml"/>
          <Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/>
          <Override PartName="/xl/worksheets/sheet1.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/>
          <Override PartName="/xl/styles.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml"/>
        </Types>
        """;
    private const string RootRelationships = """
        <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
          <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml"/>
        </Relationships>
        """;
    private const string Workbook = """
        <workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships">
          <bookViews><workbookView/></bookViews>
          <sheets><sheet name="Raqam" sheetId="1" r:id="rId1"/></sheets>
        </workbook>
        """;
    private const string WorkbookRelationships = """
        <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
          <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet1.xml"/>
          <Relationship Id="rId2" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles" Target="styles.xml"/>
        </Relationships>
        """;
    private const string Styles = """
        <styleSheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main">
          <numFmts count="1"><numFmt numFmtId="164" formatCode="yyyy-mm-dd"/></numFmts>
          <fonts count="2">
            <font><sz val="11"/><name val="Calibri"/></font>
            <font><b/><color rgb="FFFFFFFF"/><sz val="11"/><name val="Calibri"/></font>
          </fonts>
          <fills count="3">
            <fill><patternFill patternType="none"/></fill>
            <fill><patternFill patternType="gray125"/></fill>
            <fill><patternFill patternType="solid"><fgColor rgb="FF234F75"/><bgColor indexed="64"/></patternFill></fill>
          </fills>
          <borders count="1"><border><left/><right/><top/><bottom/><diagonal/></border></borders>
          <cellStyleXfs count="1"><xf numFmtId="0" fontId="0" fillId="0" borderId="0"/></cellStyleXfs>
          <cellXfs count="5">
            <xf numFmtId="0" fontId="0" fillId="0" borderId="0" xfId="0"/>
            <xf numFmtId="0" fontId="1" fillId="2" borderId="0" xfId="0" applyFont="1" applyFill="1"/>
            <xf numFmtId="4" fontId="0" fillId="0" borderId="0" xfId="0" applyNumberFormat="1"/>
            <xf numFmtId="164" fontId="0" fillId="0" borderId="0" xfId="0" applyNumberFormat="1"/>
            <xf numFmtId="49" fontId="0" fillId="0" borderId="0" xfId="0" applyNumberFormat="1"/>
          </cellXfs>
          <cellStyles count="1"><cellStyle name="Normal" xfId="0" builtinId="0"/></cellStyles>
        </styleSheet>
        """;

    public static byte[] Write(ExportTable table, CancellationToken ct = default)
    {
        if (table.Rows.Count > MaxRows)
            throw new DomainException($"Excel export contains more than {MaxRows} rows. Narrow the filters and try again.");
        if (table.Headings.Count is < 1 or > 16384 || table.Rows.Any(row => row.Length != table.Headings.Count))
            throw new InvalidOperationException("Invalid export table shape.");

        using var stream = new MemoryStream();
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            Part(archive, "[Content_Types].xml", ContentTypes);
            Part(archive, "_rels/.rels", RootRelationships);
            Part(archive, "xl/workbook.xml", Workbook);
            Part(archive, "xl/_rels/workbook.xml.rels", WorkbookRelationships);
            Part(archive, "xl/styles.xml", Styles);
            using var sheet = archive.CreateEntry("xl/worksheets/sheet1.xml", CompressionLevel.Fastest).Open();
            using var writer = XmlWriter.Create(sheet, new XmlWriterSettings { Encoding = new UTF8Encoding(false) });
            WriteSheet(writer, table, ct);
        }
        return stream.ToArray();
    }

    private static void Part(ZipArchive archive, string path, string xml)
    {
        using var part = archive.CreateEntry(path, CompressionLevel.Fastest).Open();
        using var writer = new StreamWriter(part, new UTF8Encoding(false));
        writer.Write(xml);
    }

    private static void WriteSheet(XmlWriter writer, ExportTable table, CancellationToken ct)
    {
        var range = $"A1:{Column(table.Headings.Count)}{table.Rows.Count + 1}";
        writer.WriteStartDocument();
        writer.WriteStartElement("worksheet", Spreadsheet);
        writer.WriteStartElement("dimension", Spreadsheet);
        writer.WriteAttributeString("ref", range);
        writer.WriteEndElement();
        writer.WriteStartElement("sheetViews", Spreadsheet);
        writer.WriteStartElement("sheetView", Spreadsheet);
        writer.WriteAttributeString("workbookViewId", "0");
        writer.WriteStartElement("pane", Spreadsheet);
        writer.WriteAttributeString("ySplit", "1");
        writer.WriteAttributeString("topLeftCell", "A2");
        writer.WriteAttributeString("activePane", "bottomLeft");
        writer.WriteAttributeString("state", "frozen");
        writer.WriteEndElement(); // pane
        writer.WriteEndElement(); // sheetView
        writer.WriteEndElement(); // sheetViews
        writer.WriteStartElement("cols", Spreadsheet);
        for (var i = 0; i < table.Headings.Count; i++)
        {
            var heading = table.Headings[i];
            var width = heading is "Description" or "Merchant" ? 42 : Math.Clamp(heading.Length + 4, 18, 36);
            writer.WriteStartElement("col", Spreadsheet);
            writer.WriteAttributeString("min", (i + 1).ToString(CultureInfo.InvariantCulture));
            writer.WriteAttributeString("max", (i + 1).ToString(CultureInfo.InvariantCulture));
            writer.WriteAttributeString("width", width.ToString(CultureInfo.InvariantCulture));
            writer.WriteAttributeString("customWidth", "1");
            writer.WriteEndElement();
        }
        writer.WriteEndElement(); // cols
        writer.WriteStartElement("sheetData", Spreadsheet);
        Row(writer, 1, table.Headings.Cast<object?>().ToArray(), header: true);
        for (var i = 0; i < table.Rows.Count; i++)
        {
            ct.ThrowIfCancellationRequested();
            Row(writer, i + 2, table.Rows[i], header: false);
        }
        writer.WriteEndElement(); // sheetData
        writer.WriteStartElement("autoFilter", Spreadsheet);
        writer.WriteAttributeString("ref", range);
        writer.WriteEndElement();
        writer.WriteEndElement(); // worksheet
        writer.WriteEndDocument();
    }

    private static void Row(XmlWriter writer, int row, object?[] cells, bool header)
    {
        writer.WriteStartElement("row", Spreadsheet);
        writer.WriteAttributeString("r", row.ToString(CultureInfo.InvariantCulture));
        for (var i = 0; i < cells.Length; i++)
        {
            writer.WriteStartElement("c", Spreadsheet);
            writer.WriteAttributeString("r", Column(i + 1) + row.ToString(CultureInfo.InvariantCulture));
            switch (cells[i])
            {
                case string value: Text(writer, value, header ? "1" : "0"); break;
                case decimal value when value >= -MaxExactMoney && value <= MaxExactMoney:
                    Number(writer, value.ToString("0.00", CultureInfo.InvariantCulture), "2"); break;
                case decimal value:
                    // Store the exact value as text rather than silently rounding large monetary totals.
                    Text(writer, value.ToString("0.00", CultureInfo.InvariantCulture), "4"); break;
                case int value: Number(writer, value.ToString(CultureInfo.InvariantCulture), "0"); break;
                case DateOnly date when date >= new DateOnly(1900, 1, 1):
                    // Excel retains the historical fictitious leap day 1900-02-29.
                    var epoch = date < new DateOnly(1900, 3, 1) ? new DateOnly(1899, 12, 31) : new DateOnly(1899, 12, 30);
                    Number(writer, (date.DayNumber - epoch.DayNumber).ToString(CultureInfo.InvariantCulture), "3");
                    break;
                case DateOnly date: Text(writer, date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), "4"); break;
                case null: break;
                default: throw new InvalidOperationException("Unsupported export cell type.");
            }
            writer.WriteEndElement();
        }
        writer.WriteEndElement();
    }

    private static void Number(XmlWriter writer, string value, string style)
    {
        writer.WriteAttributeString("s", style);
        writer.WriteAttributeString("t", "n");
        writer.WriteElementString("v", Spreadsheet, value);
    }

    private static void Text(XmlWriter writer, string value, string style)
    {
        writer.WriteAttributeString("s", style);
        writer.WriteAttributeString("t", "inlineStr");
        writer.WriteStartElement("is", Spreadsheet);
        writer.WriteStartElement("t", Spreadsheet);
        writer.WriteAttributeString("xml", "space", null, "preserve");
        writer.WriteString(EscapeText(value));
        writer.WriteEndElement();
        writer.WriteEndElement();
    }

    // SpreadsheetML's ST_Xstring escape keeps illegal XML characters and carriage returns
    // representable without double-decoding a user's literal "_x000D_" string.
    private static string EscapeText(string text)
    {
        var result = new StringBuilder(text.Length);
        for (var i = 0; i < text.Length; i++)
        {
            var ch = text[i];
            if (ch == '_' && i + 6 < text.Length && text[i + 1] == 'x' && text[i + 6] == '_' &&
                text.AsSpan(i + 2, 4).ToString().All(Uri.IsHexDigit))
                result.Append("_x005F_");
            else if (char.IsHighSurrogate(ch) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
                result.Append(ch).Append(text[++i]);
            else if (ch == '\r' || !XmlConvert.IsXmlChar(ch))
                result.Append("_x").Append(((int)ch).ToString("X4", CultureInfo.InvariantCulture)).Append('_');
            else
                result.Append(ch);
        }
        return result.ToString();
    }

    private static string Column(int column)
    {
        var label = "";
        while (column > 0)
        {
            column--;
            label = (char)('A' + column % 26) + label;
            column /= 26;
        }
        return label;
    }
}
