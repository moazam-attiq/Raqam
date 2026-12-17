using System.Text;
using Raqam.Domain.Common;
using Raqam.Domain.Imports;
using Xunit;

namespace Raqam.Domain.Tests;

public class CsvReaderTests
{
    private static string[][] Cells(CsvTable table) =>
        table.Records.Select(record => record.ToArray()).ToArray();

    [Fact]
    public void Parses_simple_comma_file_with_all_line_endings()
    {
        foreach (var newline in new[] { "\n", "\r\n", "\r" })
        {
            var table = CsvReader.Parse($"a,b,c{newline}1,2,3{newline}");

            Assert.Equal(',', table.Delimiter);
            Assert.Equal(new[] { new[] { "a", "b", "c" }, new[] { "1", "2", "3" } }, Cells(table));
        }
    }

    [Fact]
    public void Last_record_without_a_line_break_is_kept()
    {
        var table = CsvReader.Parse("a,b\n1,2");

        Assert.Equal(2, table.Records.Count);
        Assert.Equal(new[] { "1", "2" }, table.Records[1].ToArray());
    }

    [Fact]
    public void Quoted_values_keep_delimiters_quotes_and_line_breaks()
    {
        var table = CsvReader.Parse("a,b\n\"x, y\",\"say \"\"hi\"\"\"\n\"line1\nline2\",z\n");

        Assert.Equal("x, y", table.Records[1][0]);
        Assert.Equal("say \"hi\"", table.Records[1][1]);
        Assert.Equal("line1\nline2", table.Records[2][0]);
        Assert.Equal("z", table.Records[2][1]);
    }

    [Fact]
    public void Formula_looking_values_are_plain_text()
    {
        var table = CsvReader.Parse("a,b\n=SUM(A1),@cmd\n");

        Assert.Equal("=SUM(A1)", table.Records[1][0]);
        Assert.Equal("@cmd", table.Records[1][1]);
    }

    [Fact]
    public void Blank_line_is_kept_so_record_positions_match_file_lines()
    {
        var table = CsvReader.Parse("a,b\n\n1,2\n");

        Assert.Equal(3, table.Records.Count);
        Assert.Equal(new[] { "" }, table.Records[1].ToArray());
    }

    [Theory]
    [InlineData("a;b;c\n1;2;3\n", ';')]
    [InlineData("a\tb\tc\n1\t2\t3\n", '\t')]
    [InlineData("a|b|c\n1|2|3\n", '|')]
    [InlineData("a,b,c\n1,2,3\n", ',')]
    public void Delimiter_is_detected(string text, char expected)
    {
        Assert.Equal(expected, CsvReader.Parse(text).Delimiter);
    }

    [Fact]
    public void Delimiter_detection_ignores_a_few_lines_of_account_details_above_the_header()
    {
        var table = CsvReader.Parse("Account Statement\nCustomer: Ali, Khan\nDate;Description;Amount\n01/01/2026;Rent;5000\n02/01/2026;Food;300\n");

        Assert.Equal(';', table.Delimiter);
    }

    [Fact]
    public void A_given_delimiter_wins_over_detection()
    {
        var table = CsvReader.Parse("a;b,c\n1;2,3\n", delimiter: ',');

        Assert.Equal(new[] { "a;b", "c" }, table.Records[0].ToArray());
    }

    [Fact]
    public void Unclosed_quote_is_refused()
    {
        Assert.Throws<DomainException>(() => CsvReader.Parse("a,b\n\"oops,2\n"));
    }

    [Fact]
    public void Too_many_columns_is_refused()
    {
        var header = string.Join(',', Enumerable.Range(0, CsvReader.MaxColumns + 1));

        Assert.Throws<DomainException>(() => CsvReader.Parse(header + "\n"));
    }

    [Fact]
    public void Too_many_rows_is_refused()
    {
        var text = string.Join('\n', Enumerable.Repeat("a,b", CsvReader.MaxRecords + 1));

        Assert.Throws<DomainException>(() => CsvReader.Parse(text));
    }

    [Fact]
    public void Exactly_the_row_limit_is_accepted()
    {
        var text = string.Join('\n', Enumerable.Repeat("a,b", CsvReader.MaxRecords));

        Assert.Equal(CsvReader.MaxRecords, CsvReader.Parse(text).Records.Count);
    }

    [Fact]
    public void A_very_long_value_is_refused()
    {
        var text = "a,b\n" + new string('x', CsvReader.MaxCellLength + 1) + ",1\n";

        Assert.Throws<DomainException>(() => CsvReader.Parse(text));
    }

    [Fact]
    public void ColumnCount_is_the_widest_record()
    {
        Assert.Equal(3, CsvReader.Parse("a,b\n1,2,3\n").ColumnCount);
    }

    [Fact]
    public void Decode_strips_a_byte_order_mark()
    {
        var bytes = new byte[] { 0xEF, 0xBB, 0xBF }.Concat(Encoding.UTF8.GetBytes("Date,Amount\n")).ToArray();

        Assert.Equal("Date,Amount\n", CsvReader.Decode(bytes));
    }

    [Fact]
    public void Decode_keeps_non_ascii_text()
    {
        Assert.Equal("Café ₨", CsvReader.Decode(Encoding.UTF8.GetBytes("Café ₨")));
    }

    [Fact]
    public void Decode_refuses_an_empty_file()
    {
        Assert.Throws<DomainException>(() => CsvReader.Decode([]));
    }

    [Fact]
    public void Decode_refuses_a_file_over_the_size_limit()
    {
        Assert.Throws<DomainException>(() => CsvReader.Decode(new byte[CsvReader.MaxBytes + 1]));
    }

    [Fact]
    public void Decode_refuses_other_encodings()
    {
        // "café" saved as Latin-1: the é is a single 0xE9 byte, which is not valid UTF-8.
        var latin1 = new byte[] { 0x63, 0x61, 0x66, 0xE9 };

        Assert.Throws<DomainException>(() => CsvReader.Decode(latin1));
    }

    [Theory]
    [InlineData(0x50, 0x4B, 0x03, 0x04)] // .xlsx / zip
    [InlineData(0x25, 0x50, 0x44, 0x46)] // PDF
    [InlineData(0xD0, 0xCF, 0x11, 0xE0)] // old .xls
    public void Decode_refuses_binary_files_whatever_they_are_called(byte b0, byte b1, byte b2, byte b3)
    {
        var bytes = new byte[] { b0, b1, b2, b3, 0x41, 0x42 };

        Assert.Throws<DomainException>(() => CsvReader.Decode(bytes));
    }

    [Fact]
    public void Decode_refuses_text_with_a_zero_byte()
    {
        // UTF-16 text has a zero byte next to every ASCII character.
        Assert.Throws<DomainException>(() => CsvReader.Decode(Encoding.Unicode.GetBytes("a,b\n")));
    }
}
