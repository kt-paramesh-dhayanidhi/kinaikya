using System.IO.Compression;
using System.Security;
using System.Text;
using System.Text.RegularExpressions;

namespace KinAikya.IntegrationTests.Statements;

/// <summary>
/// Statement files built in code (the tester never writes fixtures). Layouts follow samples/statements/README.md and the
/// shapes of the synthetic sample files; names and numbers are made up.
/// </summary>
internal static class StatementTestData
{
    public static string RepoRoot { get; } = FindRepoRoot();

    /// <summary>
    /// The synthetic password of tests/Fixtures/tricky/sbi_savings_text_password_protected.pdf, read from the human-owned
    /// tests/Fixtures/README.md (its single source of truth) instead of being hard-coded in test source.
    /// </summary>
    public static string ProtectedPdfPassword { get; } = ReadFixturePasswordFromReadme();

    /// <summary>Read-only access to a committed fixture or sample, e.g. ("tests", "Fixtures", "tricky", "x.pdf").</summary>
    public static byte[] ReadRepoFile(params string[] relativeParts) =>
        File.ReadAllBytes(Path.Combine([RepoRoot, .. relativeParts]));

    public static byte[] ImageOnlyPdf() => ReadRepoFile("tests", "Fixtures", "tricky", "image_only_must_reject.pdf");
    public static byte[] PasswordProtectedSbiPdf() => ReadRepoFile("tests", "Fixtures", "tricky", "sbi_savings_text_password_protected.pdf");
    public static byte[] SbiTextPdf() => ReadRepoFile("samples", "statements", "sbi_savings_text.pdf");
    public static byte[] AxisSampleXlsx() => ReadRepoFile("samples", "statements", "axis_savings.xlsx");

    public static byte[] Utf8(string text) => Encoding.UTF8.GetBytes(text);

    /// <summary>Deterministic junk bytes (fixed seed) for "unreadable file" cases.</summary>
    public static byte[] RandomBytes(int length, int seed = 42)
    {
        var bytes = new byte[length];
        new Random(seed).NextBytes(bytes);
        return bytes;
    }

    // ---------- SBI CSV: 6 preamble lines, then the header (README; SbiCsvStatementParser) ----------
    public const string SbiHeader = "Txn Date,Value Date,Description,Ref No./Cheque No.,Debit,Credit,Balance";

    private const string SbiPreamble =
        "Account Name : TEST MEMBER\n" +
        "Address : (synthetic) BENGALURU\n" +
        "Account Number : XXXXXXX0000\n" +
        "IFS Code : SBIN0000001\n" +
        "Statement of Account : 01 Sep 2026 to 30 Sep 2026\n" +
        "\n";

    public static string SbiRow(string date, string narration, string debit, string credit, string balance, string reference = "") =>
        Csv(date, date, narration, reference, debit, credit, balance);

    public static byte[] SbiCsv(params string[] rows) => Utf8(SbiPreamble + SbiHeader + "\n" + Lines(rows));

    // ---------- HDFC savings CSV (README: dd/MM/yy, no commas, separate Withdrawal/Deposit) ----------
    public const string HdfcHeader = "Date,Narration,Chq./Ref.No.,Value Dt,Withdrawal Amt.,Deposit Amt.,Closing Balance";

    public static string HdfcRow(string date, string narration, string withdrawal, string deposit, string balance, string reference = "0000000000001") =>
        Csv(date, narration, reference, date, withdrawal, deposit, balance);

    public static byte[] HdfcCsv(params string[] rows) => Utf8(HdfcHeader + "\n" + Lines(rows));

    // ---------- ICICI savings CSV (README: dd/MM/yyyy, "0.0" on the unused side) ----------
    public const string IciciHeader =
        "S No.,Value Date,Transaction Date,Cheque Number,Transaction Remarks,Withdrawal Amount (INR ),Deposit Amount (INR ),Balance (INR )";

    public static string IciciRow(int serial, string date, string remarks, string withdrawal, string deposit, string balance) =>
        Csv(serial.ToString(), date, date, "", remarks, withdrawal, deposit, balance);

    public static byte[] IciciCsv(params string[] rows) => Utf8(IciciHeader + "\n" + Lines(rows));

    // ---------- DBS CSV (README: d MMM yyyy, lakh commas) ----------
    public const string DbsHeader = "Date,Description,Debit,Credit,Balance";

    public static string DbsRow(string date, string description, string debit, string credit, string balance) =>
        Csv(date, description, debit, credit, balance);

    public static byte[] DbsCsv(params string[] rows) => Utf8(DbsHeader + "\n" + Lines(rows));

    // ---------- HDFC credit card CSV (README: one Amount column, credits end with " Cr") ----------
    public const string HdfcCardHeader = "Date,Transaction Description,Amount (in Rs.)";

    public static string HdfcCardRow(string date, string description, string amount) => Csv(date, description, amount);

    public static byte[] HdfcCardCsv(params string[] rows) => Utf8(HdfcCardHeader + "\n" + Lines(rows));

    // ---------- ICICI credit card CSV (README: one Amount column, credits end with " CR") ----------
    public const string IciciCardHeader = "Date,Transaction Details,Reference Number,Amount (INR)";

    public static string IciciCardRow(string date, string details, string amount, string reference = "10000000001") =>
        Csv(date, details, reference, amount);

    public static byte[] IciciCardCsv(params string[] rows) => Utf8(IciciCardHeader + "\n" + Lines(rows));

    // ---------- Axis XLSX (README + axis_savings.xlsx: 5 preamble rows, header on row 6, text dates, numeric amounts) ----------
    public sealed record AxisRow(int Serial, string TranDate, string Particulars, string? Dr, string? Cr, string? Bal, string? ChqNo = null);

    private static readonly string[] AxisHeader = ["SRL NO", "Tran Date", "CHQNO", "PARTICULARS", "DR", "CR", "BAL", "SOL"];

    /// <summary>
    /// A minimal, valid .xlsx (one sheet, inline strings, numeric amount cells) shaped like samples/statements/axis_savings.xlsx.
    /// Amounts are passed as the literal text of a numeric cell (e.g. "0.29") so tests control exactly what the file holds.
    /// </summary>
    public static byte[] AxisXlsx(params AxisRow[] rows)
    {
        var sheet = new StringBuilder();
        string[] preamble = ["Axis Bank (synthetic sample)", "Customer: TEST MEMBER", "Account No: XXXXXXXXXX0000",
            "Statement period: 01-09-2026 to 30-09-2026"];
        var r = 1;
        foreach (var line in preamble)
        {
            sheet.Append($"<row r=\"{r}\">{TextCell("A", r, line)}</row>");
            r++;
        }
        sheet.Append($"<row r=\"{r}\"/>");
        r++;

        sheet.Append($"<row r=\"{r}\">");
        for (var c = 0; c < AxisHeader.Length; c++) sheet.Append(TextCell(((char)('A' + c)).ToString(), r, AxisHeader[c]));
        sheet.Append("</row>");
        r++;

        foreach (var row in rows)
        {
            sheet.Append($"<row r=\"{r}\">");
            sheet.Append(NumberCell("A", r, row.Serial.ToString()));
            sheet.Append(TextCell("B", r, row.TranDate));
            if (row.ChqNo is not null) sheet.Append(TextCell("C", r, row.ChqNo));
            sheet.Append(TextCell("D", r, row.Particulars));
            if (row.Dr is not null) sheet.Append(NumberCell("E", r, row.Dr));
            if (row.Cr is not null) sheet.Append(NumberCell("F", r, row.Cr));
            if (row.Bal is not null) sheet.Append(NumberCell("G", r, row.Bal));
            sheet.Append(TextCell("H", r, "0042"));
            sheet.Append("</row>");
            r++;
        }

        return Xlsx(sheet.ToString());
    }

    private static string TextCell(string col, int row, string text) =>
        $"<c r=\"{col}{row}\" t=\"inlineStr\"><is><t>{SecurityElement.Escape(text)}</t></is></c>";

    private static string NumberCell(string col, int row, string number) =>
        $"<c r=\"{col}{row}\" t=\"n\"><v>{number}</v></c>";

    private static byte[] Xlsx(string sheetDataInner)
    {
        const string main = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        const string rel = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
        const string pkgRel = "http://schemas.openxmlformats.org/package/2006/relationships";
        const string decl = "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>";

        var parts = new (string Name, string Xml)[]
        {
            ("[Content_Types].xml",
                decl + "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">" +
                "<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>" +
                "<Default Extension=\"xml\" ContentType=\"application/xml\"/>" +
                "<Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/>" +
                "<Override PartName=\"/xl/worksheets/sheet1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/>" +
                "<Override PartName=\"/xl/styles.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml\"/>" +
                "</Types>"),
            ("_rels/.rels",
                decl + $"<Relationships xmlns=\"{pkgRel}\">" +
                $"<Relationship Id=\"rId1\" Type=\"{rel}/officeDocument\" Target=\"xl/workbook.xml\"/></Relationships>"),
            ("xl/workbook.xml",
                decl + $"<workbook xmlns=\"{main}\" xmlns:r=\"{rel}\">" +
                "<sheets><sheet name=\"Statement\" sheetId=\"1\" r:id=\"rId1\"/></sheets></workbook>"),
            ("xl/_rels/workbook.xml.rels",
                decl + $"<Relationships xmlns=\"{pkgRel}\">" +
                $"<Relationship Id=\"rId1\" Type=\"{rel}/worksheet\" Target=\"worksheets/sheet1.xml\"/>" +
                $"<Relationship Id=\"rId2\" Type=\"{rel}/styles\" Target=\"styles.xml\"/></Relationships>"),
            ("xl/styles.xml",
                decl + $"<styleSheet xmlns=\"{main}\">" +
                "<fonts count=\"1\"><font/></fonts><fills count=\"1\"><fill/></fills><borders count=\"1\"><border/></borders>" +
                "<cellStyleXfs count=\"1\"><xf/></cellStyleXfs><cellXfs count=\"1\"><xf/></cellXfs></styleSheet>"),
            ("xl/worksheets/sheet1.xml",
                decl + $"<worksheet xmlns=\"{main}\"><sheetData>{sheetDataInner}</sheetData></worksheet>"),
        };

        using var buffer = new MemoryStream();
        using (var zip = new ZipArchive(buffer, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var (name, xml) in parts)
            {
                using var writer = new StreamWriter(zip.CreateEntry(name).Open(), new UTF8Encoding(false));
                writer.Write(xml);
            }
        }
        return buffer.ToArray();
    }

    // ---------- CSV helpers ----------
    private static string Lines(string[] rows) => rows.Length == 0 ? "" : string.Join("\n", rows) + "\n";

    private static string Csv(params string[] cells) => string.Join(',', cells.Select(Quote));

    /// <summary>Quotes a cell only when CSV needs it (comma, quote, line break), as the sample files do.</summary>
    private static string Quote(string cell) =>
        cell.IndexOfAny([',', '"', '\n', '\r']) >= 0 ? "\"" + cell.Replace("\"", "\"\"") + "\"" : cell;

    private static string FindRepoRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "KinAikya.sln")))
                return dir.FullName;
        }
        throw new InvalidOperationException("Test setup: could not find KinAikya.sln above " + AppContext.BaseDirectory);
    }

    private static string ReadFixturePasswordFromReadme()
    {
        var readme = File.ReadAllLines(Path.Combine(RepoRoot, "tests", "Fixtures", "README.md"));
        var line = readme.FirstOrDefault(l => l.Contains("sbi_savings_text_password_protected.pdf", StringComparison.Ordinal))
            ?? throw new InvalidOperationException("Test setup: tests/Fixtures/README.md no longer describes the protected PDF.");
        var match = Regex.Match(line, @"password `([^`]+)`");
        if (!match.Success)
            throw new InvalidOperationException("Test setup: tests/Fixtures/README.md no longer states the protected PDF's password.");
        return match.Groups[1].Value;
    }
}
