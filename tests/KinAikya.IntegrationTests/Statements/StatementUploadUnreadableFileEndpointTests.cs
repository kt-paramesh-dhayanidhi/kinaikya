using System.Net;
using FluentAssertions;
using static KinAikya.IntegrationTests.Statements.StatementTestData;

namespace KinAikya.IntegrationTests.Statements;

/// <summary>
/// BR-02 "reject ... unreadable files with a clear reason" (human decisions 2 and 3), through POST /api/v1/statements.
/// </summary>
public sealed class StatementUploadUnreadableFileEndpointTests : StatementEndpointTestBase
{
    [Theory] // protects against: an empty upload being reported under some other field, or not naming the cause
    [InlineData("statement.csv")]
    [InlineData("statement.xlsx")]
    [InlineData("statement.pdf")]
    public async Task Upload_EmptyFile_ReturnsRejectedWithFileError(string fileName)
    {
        var client = await FamilyMemberClient();

        var response = await Upload(client, "Sbi", fileName, []);

        await ShouldBeRejectedWithFileError(response, "empty");
    }

    [Theory] // protects against: a truncated or mislabelled file crashing the parser or being dismissed as "not supported"
    [InlineData("Sbi", "truncated.csv")]
    [InlineData("Sbi", "truncated.pdf")]
    [InlineData("Sbi", "text-renamed.pdf")]
    [InlineData("Axis", "truncated.xlsx")]
    public async Task Upload_CorruptOrTruncatedFile_ReturnsRejectedWithFileError(string issuer, string fileName)
    {
        var content = fileName switch
        {
            // the last row stops mid-narration: 3 columns instead of 7
            "truncated.csv" => Utf8(System.Text.Encoding.UTF8.GetString(SbiCsv(
                SbiRow("1 Sep 2026", "TEST ONE", "", "1,000.00", "1,000.00"))) + "2 Sep 2026,2 Sep 2026,TEST TW"),
            "truncated.pdf" => SbiTextPdf()[..(SbiTextPdf().Length / 3)],
            "text-renamed.pdf" => Utf8("This is a plain text note, not a PDF."),
            "truncated.xlsx" => AxisXlsx(new AxisRow(1, "01-09-2026", "TEST", Dr: "100", Cr: null, Bal: "1000"))[..200],
            _ => throw new ArgumentOutOfRangeException(nameof(fileName)),
        };
        var client = await FamilyMemberClient();

        var response = await Upload(client, issuer, fileName, content);

        var messages = await FileErrorMessages(response);
        // CSV, XLSX and PDF are supported file types (BR-02), so "not supported" is not a clear reason for a damaged file.
        messages.Should().NotContain(m => m.Contains("not supported", StringComparison.OrdinalIgnoreCase));
    }

    [Theory] // protects against: a statement with only a header being accepted as an empty import (human decision 3)
    [InlineData("Sbi", "header-only.csv")]
    [InlineData("Hdfc", "header-only.csv")]
    [InlineData("Icici", "header-only.csv")]
    [InlineData("Dbs", "header-only.csv")]
    [InlineData("Axis", "header-only.xlsx")]
    public async Task Upload_HeaderOnlyNoRows_ReturnsRejectedWithNoTransactionsFound(string issuer, string fileName)
    {
        var content = issuer switch
        {
            "Sbi" => SbiCsv(),
            "Hdfc" => HdfcCsv(),
            "Icici" => IciciCsv(),
            "Dbs" => DbsCsv(),
            "Axis" => AxisXlsx(),
            _ => throw new ArgumentOutOfRangeException(nameof(issuer)),
        };
        var client = await FamilyMemberClient();

        var response = await Upload(client, issuer, fileName, content);

        await ShouldBeRejectedWithFileError(response, "no transactions found");
    }

    [Theory] // protects against: a non-statement file type being reported under another field or without naming the cause (human decision 3)
    [InlineData("statement.txt")]
    [InlineData("statement.docx")]
    [InlineData("statement.jpg")]
    [InlineData("statement")]
    public async Task Upload_UnsupportedExtension_ReturnsRejectedWithUnsupportedFileType(string fileName)
    {
        var client = await FamilyMemberClient();

        var response = await Upload(client, "Sbi", fileName,
            SbiCsv(SbiRow("1 Sep 2026", "TEST", "", "1,000.00", "1,000.00")));

        await ShouldBeRejectedWithFileError(response, "unsupported file type");
    }

    [Theory] // protects against: a parser throwing on junk bytes (500) instead of returning a rejection
    [InlineData("Sbi")]
    [InlineData("Hdfc")]
    [InlineData("Icici")]
    [InlineData("Axis")]
    [InlineData("Dbs")]
    public async Task Upload_UnreadableFile_DoesNotThrow(string issuer)
    {
        var client = await FamilyMemberClient();

        foreach (var fileName in new[] { "junk.csv", "junk.xlsx", "junk.pdf" })
        {
            var response = await Upload(client, issuer, fileName, RandomBytes(4096));

            response.StatusCode.Should().Be(HttpStatusCode.BadRequest, "{0} {1} must be rejected, not crash", issuer, fileName);
            await FileErrorMessages(response);
        }
    }
}
