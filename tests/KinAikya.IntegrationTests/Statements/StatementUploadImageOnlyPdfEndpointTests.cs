using FluentAssertions;
using static KinAikya.IntegrationTests.Statements.StatementTestData;

namespace KinAikya.IntegrationTests.Statements;

/// <summary>
/// BR-02 "reject scanned/image PDFs ... with a clear reason; nothing half-imported".
/// Fixture: tests/Fixtures/tricky/image_only_must_reject.pdf (no text layer). Control: samples/statements/sbi_savings_text.pdf.
/// </summary>
public sealed class StatementUploadImageOnlyPdfEndpointTests : StatementEndpointTestBase
{
    [Fact] // protects against: a scanned PDF being rejected with a vague reason (or as "unsupported") instead of saying it is an image
    public async Task Upload_ImageOnlyPdf_ReturnsRejectedWithImageReason()
    {
        var client = await FamilyMemberClient();

        var response = await Upload(client, "Sbi", "image_only_must_reject.pdf", ImageOnlyPdf());

        await ShouldBeRejectedWithFileError(response, "image");
    }

    [Fact] // protects against: rows (e.g. from OCR or partial text) being stored from a PDF that was rejected
    public async Task Upload_ImageOnlyPdf_PersistsZeroTransactions()
    {
        var client = await FamilyMemberClient();

        var response = await Upload(client, "Sbi", "image_only_must_reject.pdf", ImageOnlyPdf());

        await FileErrorMessages(response); // rejected
        (await PersistedTransactionCount()).Should().Be(0);
    }

    [Fact] // protects against: the image-only check being so broad that a normal text PDF is rejected too
    public async Task Upload_TextPdf_IsNotRejectedAsImageOnly()
    {
        var client = await FamilyMemberClient();

        var result = await ShouldBeImported(await Upload(client, "Sbi", "sbi_savings_text.pdf", SbiTextPdf()));

        result.RowsParsed.Should().Be(10); // samples/statements/labels.csv: sbi_savings_text.pdf rows 1-10
    }
}
