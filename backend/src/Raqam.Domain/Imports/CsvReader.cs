using System.Text;
using Raqam.Domain.Common;

namespace Raqam.Domain.Imports;

/// <summary>
/// A parsed CSV file: every record as a list of cells, in file order, with the delimiter that was used.
/// A blank line is kept as a record with one empty cell, so a record's position (1-based) is the line
/// the person sees in the file when each record is on one line (D056).
/// </summary>
public sealed record CsvTable(IReadOnlyList<IReadOnlyList<string>> Records, char Delimiter)
{
    public int ColumnCount => Records.Count == 0 ? 0 : Records.Max(record => record.Count);
}

/// <summary>
/// Reads a bank statement CSV safely (spec §3.6, §9): it checks the bytes really are UTF-8 text before
/// parsing, enforces size, record, column and cell limits, and never interprets a cell, so a value
/// starting with <c>=</c> is just text here. The parser handles quoted values that contain the delimiter,
/// doubled quotes and line breaks, and the three line-ending styles.
/// </summary>
public static class CsvReader
{
    public const int MaxBytes = 2 * 1024 * 1024;

    /// <summary>The header and up to 5000 rows.</summary>
    public const int MaxRecords = 5001;

    public const int MaxColumns = 50;
    public const int MaxCellLength = 2000;

    private static readonly char[] CandidateDelimiters = [',', ';', '\t', '|'];

    /// <summary>Checks the bytes are a plain UTF-8 text file within the size limit and returns the text without any byte-order mark.</summary>
    public static string Decode(byte[] bytes)
    {
        ArgumentNullException.ThrowIfNull(bytes);

        if (bytes.Length == 0)
            throw new DomainException("The file is empty.");

        if (bytes.Length > MaxBytes)
            throw new DomainException($"The file is larger than {MaxBytes / (1024 * 1024)} MB.");

        if (LooksBinary(bytes))
            throw new DomainException("This is not a CSV text file. Export the statement as CSV, not as an Excel or PDF file.");

        try
        {
            // throwOnInvalidBytes: a file in another encoding is refused, not read as garbage.
            return new UTF8Encoding(false, true).GetString(bytes).TrimStart('﻿');
        }
        catch (DecoderFallbackException)
        {
            throw new DomainException("The file is not UTF-8 text. Save it as CSV (UTF-8) and try again.");
        }
    }

    /// <summary>Parses the text. The delimiter is guessed (comma, semicolon, tab or pipe) unless one is given.</summary>
    public static CsvTable Parse(string text, char? delimiter = null)
    {
        ArgumentNullException.ThrowIfNull(text);

        var chosen = delimiter ?? DetectDelimiter(text);
        var records = new List<IReadOnlyList<string>>();
        var cells = new List<string>();
        var cell = new StringBuilder();
        var inQuotes = false;

        void EndCell()
        {
            if (cell.Length > MaxCellLength)
                throw new DomainException($"A value in the file is longer than {MaxCellLength} characters.");

            cells.Add(cell.ToString());
            cell.Clear();

            if (cells.Count > MaxColumns)
                throw new DomainException($"The file has more than {MaxColumns} columns.");
        }

        void EndRecord()
        {
            EndCell();
            records.Add(cells.ToArray());
            cells.Clear();

            if (records.Count > MaxRecords)
                throw new DomainException($"The file has more than {MaxRecords - 1} rows.");
        }

        var i = 0;
        while (i < text.Length)
        {
            var c = text[i];

            if (inQuotes)
            {
                if (c == '"')
                {
                    if (i + 1 < text.Length && text[i + 1] == '"')
                    {
                        cell.Append('"');
                        i += 2;
                        continue;
                    }

                    inQuotes = false;
                    i++;
                    continue;
                }

                cell.Append(c);
                i++;
                continue;
            }

            if (c == '"' && cell.Length == 0)
            {
                // A quote only opens a quoted value at the start of a cell.
                inQuotes = true;
                i++;
            }
            else if (c == chosen)
            {
                EndCell();
                i++;
            }
            else if (c == '\r' || c == '\n')
            {
                if (c == '\r' && i + 1 < text.Length && text[i + 1] == '\n')
                    i++;

                EndRecord();
                i++;
            }
            else
            {
                cell.Append(c);
                i++;
            }
        }

        if (inQuotes)
            throw new DomainException("The file has a quoted value that never closes. Check for a stray quote character.");

        // The last record when the file does not end with a line break.
        if (cell.Length > 0 || cells.Count > 0)
            EndRecord();

        return new CsvTable(records, chosen);
    }

    /// <summary>
    /// The candidate that splits the most of the first lines into the same number of columns. A few lines
    /// of account details above the header do not confuse it, because only lines that agree are counted.
    /// </summary>
    internal static char DetectDelimiter(string text)
    {
        var lines = text.Split('\n')
            .Select(line => line.TrimEnd('\r'))
            .Where(line => line.Length > 0)
            .Take(20)
            .ToList();

        var best = ',';
        var bestLines = 0;
        var bestCount = 0;

        foreach (var candidate in CandidateDelimiters)
        {
            var common = lines
                .Select(line => line.Count(ch => ch == candidate))
                .Where(count => count > 0)
                .GroupBy(count => count)
                .Select(group => (Count: group.Key, Lines: group.Count()))
                .OrderByDescending(group => group.Lines)
                .ThenByDescending(group => group.Count)
                .FirstOrDefault();

            if (common.Lines > bestLines || (common.Lines == bestLines && common.Lines > 0 && common.Count > bestCount))
            {
                best = candidate;
                bestLines = common.Lines;
                bestCount = common.Count;
            }
        }

        return best;
    }

    private static bool LooksBinary(byte[] bytes)
    {
        // A zip container (.xlsx, .docx), a PDF and an old Excel file are not CSV whatever the file is called.
        if (bytes.Length >= 4 && bytes[0] == 0x50 && bytes[1] == 0x4B && bytes[2] == 0x03 && bytes[3] == 0x04)
            return true;

        if (bytes.Length >= 4 && bytes[0] == 0x25 && bytes[1] == 0x50 && bytes[2] == 0x44 && bytes[3] == 0x46)
            return true;

        if (bytes.Length >= 4 && bytes[0] == 0xD0 && bytes[1] == 0xCF && bytes[2] == 0x11 && bytes[3] == 0xE0)
            return true;

        // Text never contains a zero byte.
        return Array.IndexOf(bytes, (byte)0) >= 0;
    }
}
