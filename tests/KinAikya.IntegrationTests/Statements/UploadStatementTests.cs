using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.RegularExpressions;
using FluentAssertions;
using KinAikya.Application.Features.Statements;
using KinAikya.Infrastructure.Persistence;
using KinAikya.Infrastructure.Statements;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;

namespace KinAikya.IntegrationTests.Statements;

/// <summary>
/// BR-02 (docs/BRIEF.md line 46) acceptance tests, with the human decisions of 2026-12-16:
/// password not cached between uploads and never echoed; a rejection is a plain-English message under the "file" key;
/// header-only -> "no transactions found"; unsupported extension -> "unsupported file type"; balance optional;
/// any bad row rejects the whole file; zero-amount rows are extracted as they are.
///
/// Parsing clauses call <see cref="SbiCsvStatementParser"/> on samples/statements/sbi_savings.csv. Expected values come from
/// samples/statements/labels.csv (date, narration, signed paise). labels.csv has no balance column, so expected balances
/// come from the Balance column of the statement file itself, cross-checked against
/// tests/Fixtures/tricky/sbi_wrapped_narration.expected.csv for rows 1 and 2.
///
/// Rejection and unsupported-issuer clauses go through POST /api/v1/statements, set up like CreateFamilyEndpointTests.
/// </summary>
public sealed class UploadStatementTests : IDisposable
{
    private const string StatementsUrl = "/api/v1/statements";
    private const string FamiliesUrl = "/api/v1/families";
    private const string UserHeader = "X-User-Id";

    private static readonly string RepoRoot = FindRepoRoot();
    private static readonly string Samples = Path.Combine(RepoRoot, "samples", "statements");
    private static readonly string Tricky = Path.Combine(RepoRoot, "tests", "Fixtures", "tricky");

    private readonly SqliteConnection _keepAlive;
    private readonly WebApplicationFactory<Program> _factory;

    public UploadStatementTests()
    {
        var connectionString = $"Data Source=file:statements-{Guid.NewGuid():N}?mode=memory&cache=shared;Foreign Keys=True";
        _keepAlive = new SqliteConnection(connectionString);
        _keepAlive.Open();

        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseEnvironment("Testing");
            b.UseSetting("ConnectionStrings:Default", connectionString);
        });

        using var scope = _factory.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<KinAikyaDbContext>().Database.EnsureCreated();
    }

    public void Dispose()
    {
        _factory.Dispose();
        _keepAlive.Dispose();
    }

    // ---------------------------------------------------------------------------------------------------------------
    // Clause A and B (SBI): extract date, narration, debit/credit, amount, balance — parser called directly.
    // Rows 1, 2 and 22 of sbi_savings.csv; date/narration/amount from labels.csv lines 2, 3 and 23.
    // ---------------------------------------------------------------------------------------------------------------

    public static TheoryData<int, string, string, long, long> SbiLabelledRows => new()
    {
        // row, date (labels.csv), narration (labels.csv), signed paise (labels.csv), balance paise (statement Balance column)
        { 1, "2026-09-01", "NEFT*HDFC0000001*N586904143628034*ACME SOFTWARE PVT LTD-SALARY SEP 2026", 12000000, 30500000 },
        { 2, "2026-09-02", "UPI/DR/699580686363/K SURESH/HDFC/suresh.k@okhdfcbank", -2800000, 27700000 },
        { 22, "2026-09-30", "CREDIT INTEREST", 41250, 11374180 },
    };

    [Theory]
    [MemberData(nameof(SbiLabelledRows))]
    public void Parse_SbiLayout_ExtractsAllFields(int row, string date, string narration, long amountPaise, long balancePaise)
    {
        var outcome = ParseSbi(ReadSample("sbi_savings.csv"));

        outcome.IsRejected.Should().BeFalse(outcome.RejectReason);
        outcome.Rows.Should().HaveCount(22, "labels.csv has 22 rows for sbi_savings.csv");
        var parsed = outcome.Rows[row - 1];
        parsed.Date.Should().Be(DateOnly.Parse(date));
        parsed.Narration.Should().Be(narration);
        parsed.AmountPaise.Should().Be(amountPaise);
        parsed.BalancePaise.Should().Be(balancePaise);
    }

    [Fact]
    public void Parse_ValidDebitRow_ExtractsDateNarrationAmountAndBalance()
    {
        var row2 = ParseSbi(ReadSample("sbi_savings.csv")).Rows[1];

        row2.Should().BeEquivalentTo(new
        {
            Date = new DateOnly(2026, 9, 2),
            Narration = "UPI/DR/699580686363/K SURESH/HDFC/suresh.k@okhdfcbank",
            AmountPaise = -2800000L,
            BalancePaise = (long?)27700000L,
        });
    }

    [Fact]
    public void Parse_ValidCreditRow_ExtractsDirectionAsCredit()
    {
        var row1 = ParseSbi(ReadSample("sbi_savings.csv")).Rows[0];

        row1.AmountPaise.Should().BePositive("row 1 is a salary credit (labels.csv: +12000000)");
    }

    [Fact]
    public void Parse_DebitRow_DirectionIsDebitNotCredit()
    {
        var row2 = ParseSbi(ReadSample("sbi_savings.csv")).Rows[1];

        row2.AmountPaise.Should().BeNegative("row 2 is a rent debit (labels.csv: -2800000)");
    }

    [Fact]
    public void Parse_AmountWithLakhGrouping_ExtractsExactPaise()
    {
        // "1,20,000.00" in the Credit column.
        ParseSbi(ReadSample("sbi_savings.csv")).Rows[0].AmountPaise.Should().Be(12000000);
    }

    [Fact]
    public void Parse_AmountWithPaiseFraction_ExtractsExactPaiseWithoutRounding()
    {
        // "412.50" in the Credit column of row 22.
        ParseSbi(ReadSample("sbi_savings.csv")).Rows[21].AmountPaise.Should().Be(41250);
    }

    [Theory]
    [InlineData(1, 30500000)]
    [InlineData(2, 27700000)]
    [InlineData(22, 11374180)]
    public void Parse_RowWithBalance_ExtractsBalanceInPaise(int row, long balancePaise)
    {
        ParseSbi(ReadSample("sbi_savings.csv")).Rows[row - 1].BalancePaise.Should().Be(balancePaise);
    }

    [Fact]
    public void Parse_RowWithoutBalance_ExtractsRowWithNoBalance()
    {
        // Decision 4: balance is optional. Row 2 of the sample with its Balance cell emptied.
        var text = ReplaceOnce(ReadSampleText("sbi_savings.csv"), ",\"28,000.00\",,\"2,77,000.00\"", ",\"28,000.00\",,");

        var outcome = ParseSbi(Encoding.UTF8.GetBytes(text));

        outcome.IsRejected.Should().BeFalse(outcome.RejectReason);
        outcome.Rows.Should().HaveCount(22);
        outcome.Rows[1].BalancePaise.Should().BeNull();
        outcome.Rows[1].AmountPaise.Should().Be(-2800000);
    }

    [Fact]
    public void Parse_ZeroAmountRow_ExtractsRowWithZeroAmount()
    {
        // Decision 6: zero-amount rows are extracted as they are. Row 22's credit set to 0.00.
        var text = ReplaceOnce(ReadSampleText("sbi_savings.csv"), "CREDIT INTEREST,,,412.50,", "CREDIT INTEREST,,,0.00,");

        var outcome = ParseSbi(Encoding.UTF8.GetBytes(text));

        outcome.IsRejected.Should().BeFalse(outcome.RejectReason);
        outcome.Rows.Should().HaveCount(22);
        outcome.Rows[21].AmountPaise.Should().Be(0);
        outcome.Rows[21].Narration.Should().Be("CREDIT INTEREST");
    }

    [Fact]
    public void Parse_NarrationWithInternalSpaces_ExtractsNarrationIntact()
    {
        ParseSbi(ReadSample("sbi_savings.csv")).Rows[0].Narration
            .Should().Be("NEFT*HDFC0000001*N586904143628034*ACME SOFTWARE PVT LTD-SALARY SEP 2026");
    }

    [Fact]
    public void Parse_WrappedNarration_MatchesExpectedFile()
    {
        // tests/Fixtures/tricky/sbi_wrapped_narration.expected.csv: each line break inside quotes becomes one space.
        var outcome = ParseSbi(File.ReadAllBytes(Path.Combine(Tricky, "sbi_wrapped_narration.csv")));

        outcome.IsRejected.Should().BeFalse(outcome.RejectReason);
        outcome.Rows.Select(r => (r.Date, r.Narration, r.AmountPaise, r.BalancePaise)).Should().Equal(
            (new DateOnly(2026, 9, 1), "NEFT*HDFC0000001*N586904143628034*ACME SOFTWARE PVT LTD-SALARY SEP 2026", 12000000L, (long?)30500000L),
            (new DateOnly(2026, 9, 2), "UPI/DR/699580686363/K SURESH/HDFC/ suresh.k@okhdfcbank", -2800000L, (long?)27700000L),
            (new DateOnly(2026, 9, 3), "ACH D-HOME LOAN EMI HDFC LTD- 933576480", -3240000L, (long?)24460000L),
            (new DateOnly(2026, 9, 4), "DEBIT CARD PURCHASE POS-RELIANCE FRESH BENGALURU", -284500L, (long?)24175500L),
            (new DateOnly(2026, 9, 6), "NEFT*HDFC0000001*N586904143628099* ACME SOFTWARE PVT LTD-REIMBURSEMENT", 450000L, (long?)24625500L));
    }

    // ---------------------------------------------------------------------------------------------------------------
    // Clause B: handle each issuer's layout — through the HTTP endpoint. The response carries only the row count and
    // period, so these check every labelled row arrived and the dates (2-digit years, dd/mm/yyyy, dd-mm-yyyy, the
    // HDFC card's IST-midnight row) landed on the labelled period. Debit/credit direction is not visible over HTTP.
    // ---------------------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData("Sbi", "sbi_savings.csv")]
    [InlineData("Sbi", "sbi_savings_text.pdf")]
    [InlineData("Hdfc", "hdfc_savings.csv")]
    [InlineData("Hdfc", "hdfc_credit_card.csv")]
    [InlineData("Icici", "icici_savings.csv")]
    [InlineData("Icici", "icici_credit_card.csv")]
    [InlineData("Axis", "axis_savings.xlsx")]
    [InlineData("Dbs", "dbs_savings.csv")]
    public async Task PostStatement_IssuerLayout_ImportsEveryLabelledRow(string issuer, string file)
    {
        var expected = LabelledPeriod(file);
        var client = await ClientWithFamily();

        var response = await PostStatement(client, issuer, file, ReadSample(file));

        var body = await response.Content.ReadAsStringAsync();
        response.StatusCode.Should().Be(HttpStatusCode.OK, body);
        var result = await response.Content.ReadFromJsonAsync<UploadStatementResult>();
        result!.RowsParsed.Should().Be(expected.Rows);
        result.PeriodFrom.Should().Be(expected.From);
        result.PeriodTo.Should().Be(expected.To);
    }

    [Fact]
    public async Task PostStatement_OtherIssuersLayout_ReturnsFileError()
    {
        var client = await ClientWithFamily();

        // An HDFC CSV sent as SBI must be rejected, not mis-mapped.
        var response = await PostStatement(client, "Sbi", "hdfc_savings.csv", ReadSample("hdfc_savings.csv"));

        await ShouldBeFileError(response);
    }

    // ---------------------------------------------------------------------------------------------------------------
    // Clause C: password-protected PDFs (password used once, never stored).
    // ---------------------------------------------------------------------------------------------------------------

    private const string ProtectedPdf = "sbi_savings_text_password_protected.pdf";

    [Fact]
    public async Task PostStatement_PasswordPdfWithCorrectPassword_ImportsRows()
    {
        // The protected file is an encrypted copy of sbi_savings_text.pdf (tests/Fixtures/README.md).
        var expected = LabelledPeriod("sbi_savings_text.pdf");
        var client = await ClientWithFamily();

        var response = await PostStatement(client, "Sbi", ProtectedPdf, ReadTricky(ProtectedPdf), FixturePassword());

        var body = await response.Content.ReadAsStringAsync();
        response.StatusCode.Should().Be(HttpStatusCode.OK, body);
        var result = await response.Content.ReadFromJsonAsync<UploadStatementResult>();
        result!.RowsParsed.Should().Be(expected.Rows);
        result.PeriodFrom.Should().Be(expected.From);
        result.PeriodTo.Should().Be(expected.To);
    }

    [Fact]
    public async Task PostStatement_PasswordPdfWithWrongPassword_ReturnsFileErrorNamingPassword()
    {
        var client = await ClientWithFamily();

        var response = await PostStatement(client, "Sbi", ProtectedPdf, ReadTricky(ProtectedPdf), FixturePassword() + "-wrong");

        var message = await ShouldBeFileError(response);
        message.Should().ContainEquivalentOf("password");
    }

    [Fact]
    public async Task PostStatement_PasswordPdfWithoutPassword_ReturnsFileErrorNamingPassword()
    {
        var client = await ClientWithFamily();

        var response = await PostStatement(client, "Sbi", ProtectedPdf, ReadTricky(ProtectedPdf));

        var message = await ShouldBeFileError(response);
        message.Should().ContainEquivalentOf("password");
    }

    [Fact]
    public async Task PostStatement_SecondUploadWithoutPassword_ReturnsFileError()
    {
        // Decision 1: "used once" = not cached between uploads.
        var client = await ClientWithFamily();
        var first = await PostStatement(client, "Sbi", ProtectedPdf, ReadTricky(ProtectedPdf), FixturePassword());
        first.StatusCode.Should().Be(HttpStatusCode.OK, await first.Content.ReadAsStringAsync());

        var second = await PostStatement(client, "Sbi", ProtectedPdf, ReadTricky(ProtectedPdf));

        var message = await ShouldBeFileError(second);
        message.Should().ContainEquivalentOf("password");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task PostStatement_PasswordPdf_ResponseNeverContainsPassword(bool correctPassword)
    {
        var client = await ClientWithFamily();
        var password = correctPassword ? FixturePassword() : FixturePassword() + "-wrong";

        var response = await PostStatement(client, "Sbi", ProtectedPdf, ReadTricky(ProtectedPdf), password);

        var body = await response.Content.ReadAsStringAsync();
        response.StatusCode.Should().Be(correctPassword ? HttpStatusCode.OK : HttpStatusCode.BadRequest, body);
        body.Should().NotContain(password);
        body.Should().NotContain(FixturePassword());
    }

    // ---------------------------------------------------------------------------------------------------------------
    // Clause D: reject scanned/image PDFs with a clear reason.
    // ---------------------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData("tricky", "image_only_must_reject.pdf")]
    [InlineData("samples", "bad_scanned.pdf")]
    public async Task PostStatement_ImageOnlyPdf_ReturnsFileErrorNamingImage(string folder, string file)
    {
        var client = await ClientWithFamily();
        var content = folder == "tricky" ? ReadTricky(file) : ReadSample(file);

        var response = await PostStatement(client, "Sbi", file, content);

        var message = await ShouldBeFileError(response);
        message.Should().MatchRegex("(?i)scanned|image|no text");
    }

    [Fact]
    public async Task PostStatement_TextPdf_IsNotRejectedAsImageOnly()
    {
        var client = await ClientWithFamily();

        var response = await PostStatement(client, "Sbi", "sbi_savings_text.pdf", ReadSample("sbi_savings_text.pdf"));

        response.StatusCode.Should().Be(HttpStatusCode.OK, await response.Content.ReadAsStringAsync());
    }

    // ---------------------------------------------------------------------------------------------------------------
    // Clause E: reject unreadable files with a clear reason.
    // ---------------------------------------------------------------------------------------------------------------

    [Fact]
    public async Task PostStatement_EmptyFile_ReturnsFileErrorNamingEmpty()
    {
        var client = await ClientWithFamily();

        var response = await PostStatement(client, "Sbi", "sbi_savings.csv", []);

        var message = await ShouldBeFileError(response);
        message.Should().ContainEquivalentOf("empty");
    }

    [Fact]
    public async Task PostStatement_HeaderOnlyNoRows_ReturnsNoTransactionsFound()
    {
        // sbi_savings.csv cut off after its header row.
        var text = ReadSampleText("sbi_savings.csv");
        var headerOnly = text[..(text.IndexOf("Txn Date,", StringComparison.Ordinal) + text[text.IndexOf("Txn Date,", StringComparison.Ordinal)..].IndexOf('\n') + 1)];
        var client = await ClientWithFamily();

        var response = await PostStatement(client, "Sbi", "sbi_savings.csv", Encoding.UTF8.GetBytes(headerOnly));

        var message = await ShouldBeFileError(response);
        message.Should().ContainEquivalentOf("no transactions found");
    }

    [Theory]
    [InlineData("sbi_savings.txt")]
    [InlineData("sbi_savings.docx")]
    [InlineData("sbi_savings")]
    public async Task PostStatement_UnsupportedExtension_ReturnsUnsupportedFileType(string fileName)
    {
        var client = await ClientWithFamily();

        var response = await PostStatement(client, "Sbi", fileName, ReadSample("sbi_savings.csv"));

        var message = await ShouldBeFileError(response);
        message.Should().ContainEquivalentOf("unsupported file type");
    }

    [Fact]
    public async Task PostStatement_TruncatedPdf_ReturnsFileErrorNotUnsupported()
    {
        // No wording was decided for a damaged file; it must be a file error that is not "not supported yet".
        var pdf = ReadSample("sbi_savings_text.pdf");
        var client = await ClientWithFamily();

        var response = await PostStatement(client, "Sbi", "sbi_savings_text.pdf", pdf[..(pdf.Length / 2)]);

        var message = await ShouldBeFileError(response);
        message.Should().NotContainEquivalentOf("not supported");
    }

    // ---------------------------------------------------------------------------------------------------------------
    // Clause F: nothing half-imported (decision 5: parse errors only; any bad row rejects the whole file).
    // There is no transaction store yet, so "nothing stored" cannot be observed; these check the whole file is rejected.
    // ---------------------------------------------------------------------------------------------------------------

    [Fact]
    public async Task PostStatement_MalformedRowAfterValidRows_RejectsWholeFile()
    {
        // Row 11's date made unreadable; rows 1-10 are valid.
        var text = ReplaceOnce(ReadSampleText("sbi_savings.csv"), "12 Sep 2026,12 Sep 2026,", "2026-09-12,12 Sep 2026,");
        var client = await ClientWithFamily();

        var response = await PostStatement(client, "Sbi", "sbi_savings.csv", Encoding.UTF8.GetBytes(text));

        await ShouldBeFileError(response);
    }

    [Fact]
    public async Task PostStatement_MalformedLastRow_RejectsWholeFile()
    {
        // Row 22's credit made unreadable.
        var text = ReplaceOnce(ReadSampleText("sbi_savings.csv"), "CREDIT INTEREST,,,412.50,", "CREDIT INTEREST,,,four hundred,");
        var client = await ClientWithFamily();

        var response = await PostStatement(client, "Sbi", "sbi_savings.csv", Encoding.UTF8.GetBytes(text));

        await ShouldBeFileError(response);
    }

    [Fact]
    public async Task PostStatement_AllRowsValid_StoresEveryRow()
    {
        var client = await ClientWithFamily();

        var response = await PostStatement(client, "Sbi", "sbi_savings.csv", ReadSample("sbi_savings.csv"));

        response.StatusCode.Should().Be(HttpStatusCode.OK, await response.Content.ReadAsStringAsync());
        var result = await response.Content.ReadFromJsonAsync<UploadStatementResult>();
        result!.RowsParsed.Should().Be(22);
        result.Stored.Should().BeTrue("a valid file's rows must be imported, not only parsed");
    }

    // ---------------------------------------------------------------------------------------------------------------
    // Helpers
    // ---------------------------------------------------------------------------------------------------------------

    private static ParseOutcome ParseSbi(byte[] content)
    {
        using var stream = new MemoryStream(content);
        return new SbiCsvStatementParser().Parse(stream);
    }

    private async Task<HttpClient> ClientWithFamily()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add(UserHeader, Guid.NewGuid().ToString());
        var family = await client.PostAsJsonAsync(FamiliesUrl, new { name = "Menon Family" });
        family.StatusCode.Should().Be(HttpStatusCode.Created, "the uploader must belong to a family");
        return client;
    }

    private static async Task<HttpResponseMessage> PostStatement(
        HttpClient client, string issuer, string fileName, byte[] content, string? password = null)
    {
        using var form = new MultipartFormDataContent();
        form.Add(new StringContent(issuer), "issuer");
        var file = new ByteArrayContent(content);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        form.Add(file, "file", fileName);
        if (password is not null)
            form.Add(new StringContent(password), "password");
        return await client.PostAsync(StatementsUrl, form);
    }

    /// <summary>Decision 2: 400, the error is under "file", and its message is returned for the caller to check.</summary>
    private static async Task<string> ShouldBeFileError(HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync();
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest, body);
        var problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>();
        problem!.Errors.Should().ContainKey("file", "rejections of the uploaded file are reported under 'file'; body was: {0}", body);
        var message = string.Join(" ", problem.Errors["file"]);
        message.Should().NotBeNullOrWhiteSpace();
        return message;
    }

    /// <summary>Row count and first/last date for a file, from labels.csv (file,row,date are the first three fields).</summary>
    private static (int Rows, DateOnly From, DateOnly To) LabelledPeriod(string file)
    {
        var dates = File.ReadLines(Path.Combine(Samples, "labels.csv"))
            .Skip(1)
            .Select(line => line.Split(',', 4))
            .Where(f => f[0] == file)
            .Select(f => DateOnly.Parse(f[2]))
            .ToList();
        dates.Should().NotBeEmpty($"labels.csv should label {file}");
        return (dates.Count, dates.Min(), dates.Max());
    }

    /// <summary>The fixture password is documented in tests/Fixtures/README.md; read it from there, not from a literal.</summary>
    private static string FixturePassword()
    {
        var readme = File.ReadAllText(Path.Combine(RepoRoot, "tests", "Fixtures", "README.md"));
        var match = Regex.Match(readme, @"Opens only with the password `([^`]+)`");
        match.Success.Should().BeTrue("tests/Fixtures/README.md documents the fixture password");
        return match.Groups[1].Value;
    }

    /// <summary>Edits a sample in memory; fails unless the text to change occurs exactly once, so no test runs on the unedited file.</summary>
    private static string ReplaceOnce(string text, string from, string to)
    {
        var count = (text.Length - text.Replace(from, "").Length) / from.Length;
        count.Should().Be(1, "the sample should contain \"{0}\" exactly once", from);
        return text.Replace(from, to);
    }

    private static byte[] ReadSample(string file) => File.ReadAllBytes(Path.Combine(Samples, file));
    private static string ReadSampleText(string file) => File.ReadAllText(Path.Combine(Samples, file));
    private static byte[] ReadTricky(string file) => File.ReadAllBytes(Path.Combine(Tricky, file));

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "KinAikya.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("KinAikya.sln not found above the test output folder.");
    }
}
