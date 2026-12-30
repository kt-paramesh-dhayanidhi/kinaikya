using FluentAssertions;
using static KinAikya.IntegrationTests.Statements.StatementTestData;

namespace KinAikya.IntegrationTests.Statements;

/// <summary>
/// BR-02 "handle each issuer's layout", end to end through POST /api/v1/statements. Only the row count and period are
/// observable in the response; field-level checks live in StatementParserLayoutTests.
/// </summary>
public sealed class StatementUploadLayoutEndpointTests : StatementEndpointTestBase
{
    [Theory] // protects against: an issuer's parser existing but not being registered/selected by the upload endpoint
    [InlineData("Sbi", "statement.csv")]
    [InlineData("Hdfc", "statement.csv")]
    [InlineData("Hdfc", "card.csv")]
    [InlineData("Icici", "statement.csv")]
    [InlineData("Icici", "card.csv")]
    [InlineData("Axis", "statement.xlsx")]
    [InlineData("Dbs", "statement.csv")]
    public async Task Upload_EachIssuerLayout_ReturnsRowCountAndPeriod(string issuer, string fileName)
    {
        var content = (issuer, fileName) switch
        {
            ("Sbi", _) => SbiCsv(
                SbiRow("2 Sep 2026", "TEST A", "100.00", "", "1,000.00"),
                SbiRow("20 Sep 2026", "TEST B", "", "50.00", "1,050.00")),
            ("Hdfc", "card.csv") => HdfcCardCsv(
                HdfcCardRow("02/09/2026", "TEST A", "100.00"),
                HdfcCardRow("20/09/2026", "TEST B", "50.00 Cr")),
            ("Hdfc", _) => HdfcCsv(
                HdfcRow("02/09/26", "TEST A", "100.00", "", "1000.00"),
                HdfcRow("20/09/26", "TEST B", "", "50.00", "1050.00")),
            ("Icici", "card.csv") => IciciCardCsv(
                IciciCardRow("02/09/2026", "TEST A", "100.00"),
                IciciCardRow("20/09/2026", "TEST B", "50.00 CR")),
            ("Icici", _) => IciciCsv(
                IciciRow(1, "02/09/2026", "TEST A", "100.00", "0.0", "1000.00"),
                IciciRow(2, "20/09/2026", "TEST B", "0.0", "50.00", "1050.00")),
            ("Axis", _) => AxisXlsx(
                new AxisRow(1, "02-09-2026", "TEST A", Dr: "100", Cr: null, Bal: "1000"),
                new AxisRow(2, "20-09-2026", "TEST B", Dr: null, Cr: "50", Bal: "1050")),
            ("Dbs", _) => DbsCsv(
                DbsRow("2 Sep 2026", "TEST A", "100.00", "", "1,000.00"),
                DbsRow("20 Sep 2026", "TEST B", "", "50.00", "1,050.00")),
            _ => throw new ArgumentOutOfRangeException(nameof(issuer)),
        };
        var client = await FamilyMemberClient();

        var result = await ShouldBeImported(await Upload(client, issuer, fileName, content));

        result.RowsParsed.Should().Be(2);
        result.PeriodFrom.Should().Be(new DateOnly(2026, 9, 2));
        result.PeriodTo.Should().Be(new DateOnly(2026, 9, 20));
    }
}
