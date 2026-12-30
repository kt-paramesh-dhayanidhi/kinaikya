using System.Net;
using FluentAssertions;
using KinAikya.Application.Features.Statements;
using KinAikya.Domain.Statements;
using KinAikya.Infrastructure.Statements;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Fonts.Standard14Fonts;
using UglyToad.PdfPig.Writer;
using static KinAikya.IntegrationTests.Statements.RegisteredParsers;
using static KinAikya.IntegrationTests.Statements.StatementTestData;

namespace KinAikya.IntegrationTests.Statements;

/// <summary>
/// BR-02 "nothing is half-imported": a file whose rows cannot all be read exactly is rejected, never accepted with rows or amounts
/// changed or missing. Cases found in the code review of 2026-12-29. Files are built in code.
/// </summary>
public sealed class StatementNothingLostTests : StatementEndpointTestBase
{
    [Theory] // protects against: an unquoted lakh amount (3,299.00) being split and read as 3 rupees
    [InlineData(Issuer.Hdfc, HdfcCardHeader, "02/09/2026,TEST STORE,3,299.00")]
    [InlineData(Issuer.Hdfc, HdfcCardHeader, "09/09/2026,PAYMENT RECEIVED,14,200.00 Cr")]
    [InlineData(Issuer.Dbs, DbsHeader, "24 Sep 2026,UPI/X,,1,000.00,4,741.00")]
    public void Parse_RowWithMoreCellsThanTheHeader_IsRejected(Issuer issuer, string header, string row)
    {
        Parse(issuer, StatementFileFormat.Csv, Utf8($"{header}\n{row}\n")).IsRejected.Should().BeTrue();
    }

    [Fact] // protects against: the extra-cell check rejecting harmless trailing commas
    public void Parse_RowWithBlankTrailingCells_IsAccepted()
    {
        ParseAccepted(Issuer.Hdfc, StatementFileFormat.Csv, Utf8($"{HdfcCardHeader},,\n02/09/2026,TEST STORE,299.00,,\n"))
            .Should().ContainSingle().Which.AmountPaise.Should().Be(-29900);
    }

    [Fact] // protects against: inch marks in two narrations merging two transactions into one
    public void Parse_QuoteInsideUnquotedNarration_KeepsBothRows()
    {
        var rows = ParseAccepted(Issuer.Hdfc, StatementFileFormat.Csv,
            Utf8($"{HdfcCardHeader}\n02/09/2026,5\" PIPE,100.00\n03/09/2026,6\" TUBE,200.00\n"));

        rows.Select(r => (r.Narration, r.AmountPaise)).Should().Equal(("5\" PIPE", -10000L), ("6\" TUBE", -20000L));
    }

    [Fact] // protects against: a file cut off inside a quoted cell being accepted
    public void Parse_FileEndingInsideQuotes_IsRejected()
    {
        Parse(Issuer.Hdfc, StatementFileFormat.Csv, Utf8($"{HdfcCardHeader}\n02/09/2026,TEST,\"100.00")).IsRejected.Should().BeTrue();
    }

    [Theory] // protects against: a workbook re-saved by Excel (17 significant digits) being rejected or read one paisa out
    [InlineData("11.800000000000001", 1180)]
    [InlineData("0.28999999999999998", 29)]
    [InlineData("1234567.8899999999", 123456789)]
    [InlineData("99.999999999999986", 10000)]
    public void Parse_AxisAmountWithFloatingPointNoise_ReadsThePrintedPaise(string stored, long paise)
    {
        ParseAccepted(Issuer.Axis, StatementFileFormat.Excel, AxisXlsx(new AxisRow(1, "28-09-2026", "TEST", null, stored, "100")))
            .Should().ContainSingle().Which.AmountPaise.Should().Be(paise);
    }

    [Fact] // protects against: the noise rule rounding away a real third decimal
    public void Parse_AxisAmountWithRealThirdDecimal_IsRejected()
    {
        Parse(Issuer.Axis, StatementFileFormat.Excel, AxisXlsx(new AxisRow(1, "28-09-2026", "TEST", null, "10.005", "100")))
            .IsRejected.Should().BeTrue();
    }

    [Theory] // protects against: an Axis card line that is not understood being skipped or glued to the row above
    [InlineData("5/09/2026     UBER                      410.00")]
    [InlineData("Page 1 of 2")]
    public void Parse_AxisCardUnknownLine_IsRejected(string unknown)
    {
        const string header = "Date          Transaction Details     Debit (Rs.)   Credit (Rs.)";
        const string row = "02/09/2026    SWIGGY                       540.00";

        new AxisCreditCardLayoutParser().Parse([header, row, unknown]).IsRejected.Should().BeTrue();
        new AxisCreditCardLayoutParser().Parse([header, unknown, row]).IsRejected.Should().BeTrue();
    }

    [Fact] // protects against: the third line of a long narration being dropped
    public void Parse_AxisCardNarrationOnThreeLines_KeepsAllOfIt()
    {
        var outcome = new AxisCreditCardLayoutParser().Parse(
        [
            "Date          Transaction Details     Debit (Rs.)   Credit (Rs.)",
            "02/09/2026    LINE ONE                               540.00",
            "              LINE TWO",
            "              LINE THREE",
        ]);

        outcome.Rows.Should().ContainSingle().Which.Narration.Should().Be("LINE ONE LINE TWO LINE THREE");
    }

    [Fact] // the control for the two tests below: the PDF built here is a layout the parser accepts, with a wrapped narration
    public void Parse_SbiPdfWithWrappedNarration_JoinsIt()
    {
        ParseAccepted(Issuer.Sbi, StatementFileFormat.Pdf, SbiPdf((100, "WRAPPED TEXT")))
            .Should().ContainSingle().Which.Narration.Should().Be("TEST PAYEE WRAPPED TEXT");
    }

    [Theory] // protects against: page furniture joining a narration, which also changes its duplicate key (ADR 0004)
    [InlineData("Page 1 of 2")]
    [InlineData("Account Name: TEST MEMBER")]
    public void Parse_SbiPdfWithTextOutsideTheTable_IsRejected(string furniture)
    {
        Parse(Issuer.Sbi, StatementFileFormat.Pdf, SbiPdf((48, furniture))).IsRejected.Should().BeTrue();
    }

    [Fact] // protects against: the transactions on a scanned page vanishing from an otherwise readable PDF
    public void Parse_PdfWithOneScannedPage_IsRejectedAsImage()
    {
        var outcome = Parse(Issuer.Sbi, StatementFileFormat.Pdf, SbiPdf((100, "WRAPPED TEXT"), addImagePage: true));

        outcome.RejectReason.Should().Contain("image");
        outcome.Rows.Should().BeEmpty();
    }

    [Fact] // protects against: a malformed multipart request surfacing as a server error
    public async Task Upload_MultipartWithoutBoundary_ReturnsBadRequest()
    {
        var client = await FamilyMemberClient();
        using var content = new ByteArrayContent(Utf8("not a form"));
        content.Headers.TryAddWithoutValidation("Content-Type", "multipart/form-data");

        (await client.PostAsync(Url, content)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    /// <summary>One SBI table row followed by one extra line, placed like samples/statements/sbi_savings_text.pdf.</summary>
    private static byte[] SbiPdf((double X, string Text) extraLine, bool addImagePage = false)
    {
        var builder = new PdfDocumentBuilder();
        var font = builder.AddStandard14Font(Standard14Font.Helvetica);
        var page = builder.AddPage(PageSize.A4);
        void Text(double x, double y, string text) => page.AddText(text, 8, new PdfPoint(x, y), font);

        Text(57, 735, "Txn Date");
        Text(234, 735, "Description");
        Text(424, 735, "Debit");
        Text(467, 735, "Credit");
        Text(511, 735, "Balance");
        Text(51, 719, "2 Oct 2026");
        Text(100, 719, "TEST PAYEE");
        Text(416, 719, "28,000.00");
        Text(504, 719, "2,05,741.80");
        Text(extraLine.X, 708, extraLine.Text);

        if (addImagePage)
        {
            var onePixel = Convert.FromBase64String(
                "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==");
            builder.AddPage(PageSize.A4).AddPng(onePixel, new PdfRectangle(50, 50, 500, 700));
        }

        return builder.Build();
    }
}
