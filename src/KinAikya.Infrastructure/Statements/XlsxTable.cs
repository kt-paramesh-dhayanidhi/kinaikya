using System.Globalization;
using System.IO.Compression;
using System.Xml;
using System.Xml.Linq;

namespace KinAikya.Infrastructure.Statements;

/// <summary>
/// Reads the first worksheet of an .xlsx (a zip of XML) as rows of cell text, using only the base class library.
/// Numeric cells are read from the literal text stored in the file, so an amount never passes through a double (NFR-12).
/// </summary>
internal static class XlsxTable
{
    /// <summary>A statement has a handful of columns; cells beyond this are ignored so a bad reference cannot grow a row.</summary>
    private const int MaxColumns = 64;

    /// <summary>Limit on each unzipped part, because a small zip can expand enormously.</summary>
    private const long MaxPartCharacters = 20_000_000;

    private static readonly XNamespace Main = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";

    /// <summary>Returns null when the file is not a readable workbook.</summary>
    public static IReadOnlyList<IReadOnlyList<string>>? Read(Stream content)
    {
        try
        {
            using var zip = new ZipArchive(content, ZipArchiveMode.Read, leaveOpen: true);
            var sheet = LoadPart(zip, "xl/worksheets/sheet1.xml");
            if (sheet is null)
                return null;

            var shared = LoadPart(zip, "xl/sharedStrings.xml")?.Descendants(Main + "si").Select(TextOf).ToList() ?? [];
            return sheet.Descendants(Main + "row").Select(row => ReadCells(row, shared)).ToList();
        }
        catch (Exception e) when (e is InvalidDataException or XmlException or IOException or NotSupportedException or FormatException)
        {
            return null;
        }
    }

    private static XDocument? LoadPart(ZipArchive zip, string name)
    {
        var entry = zip.GetEntry(name);
        if (entry is null)
            return null;

        using var stream = entry.Open();
        using var reader = XmlReader.Create(stream, new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            MaxCharactersInDocument = MaxPartCharacters,
        });
        return XDocument.Load(reader);
    }

    private static IReadOnlyList<string> ReadCells(XElement row, List<string> shared)
    {
        // Empty cells are simply absent from the file, so each cell is placed by its reference ("D7" is the fourth column).
        var cells = new List<string>();
        foreach (var cell in row.Elements(Main + "c"))
        {
            var column = ColumnIndex((string?)cell.Attribute("r")) ?? cells.Count;
            if (column >= MaxColumns)
                continue;

            while (cells.Count <= column)
                cells.Add("");
            cells[column] = CellText(cell, shared);
        }

        return cells;
    }

    private static string CellText(XElement cell, List<string> shared)
    {
        var value = (string?)cell.Element(Main + "v") ?? "";
        return (string?)cell.Attribute("t") switch
        {
            "inlineStr" => cell.Element(Main + "is") is { } inline ? TextOf(inline) : "",
            "s" => int.TryParse(value, out var i) && i >= 0 && i < shared.Count
                ? shared[i]
                : throw new InvalidDataException("A cell points to a shared string that does not exist."),
            null or "n" => WithoutFloatingPointNoise(value),
            _ => value,
        };
    }

    /// <summary>
    /// Excel saves 11.8 as "11.800000000000001". When the digits after the second decimal are only that noise (a run of zeros or
    /// nines), returns the two-decimal amount. Anything else is returned unchanged, so a real third decimal is still rejected.
    /// </summary>
    private static string WithoutFloatingPointNoise(string literal)
    {
        const int noiseRun = 5;
        var dot = literal.IndexOf('.');
        if (dot < 0 || literal.Length < dot + 3 + noiseRun || !literal[(dot + 1)..].All(char.IsAsciiDigit))
            return literal;

        var tail = literal[(dot + 3)..];
        if (tail.StartsWith(new string('0', noiseRun), StringComparison.Ordinal))
            return literal[..(dot + 3)];
        if (!tail.StartsWith(new string('9', noiseRun), StringComparison.Ordinal))
            return literal;

        var sign = literal[0] == '-' ? "-" : "";
        return long.TryParse(literal[sign.Length..dot] + literal.Substring(dot + 1, 2), NumberStyles.None, CultureInfo.InvariantCulture, out var paise)
            ? string.Create(CultureInfo.InvariantCulture, $"{sign}{(paise + 1) / 100}.{(paise + 1) % 100:00}")
            : literal;
    }

    private static string TextOf(XElement element) => string.Concat(element.Descendants(Main + "t").Select(t => t.Value));

    private static int? ColumnIndex(string? reference)
    {
        var index = 0;
        foreach (var c in (reference ?? "").TakeWhile(char.IsAsciiLetterUpper).Take(3))
            index = index * 26 + (c - 'A' + 1);

        return index == 0 ? null : index - 1;
    }
}
