using FluentAssertions;
using KinAikya.Domain.Statements;
using static KinAikya.IntegrationTests.Statements.StatementTestData;

namespace KinAikya.IntegrationTests.Statements;

/// <summary>
/// BR-02 "nothing half-imported" = parse errors only (human decision 5): any bad row rejects the whole file and zero
/// transactions are persisted. Database failures are out of scope.
/// </summary>
public sealed class StatementUploadAllOrNothingEndpointTests : StatementEndpointTestBase
{
    private static readonly string[] ValidRows =
    [
        SbiRow("1 Sep 2026", "TEST SALARY", "", "1,20,000.00", "1,20,000.00"),
        SbiRow("2 Sep 2026", "TEST RENT", "28,000.00", "", "92,000.00"),
        SbiRow("3 Sep 2026", "TEST GROCERIES", "2,845.00", "", "89,155.00"),
    ];

    [Fact] // protects against: the valid rows before a bad row being stored (a half-imported statement)
    public async Task Upload_MalformedRowAfterValidRows_PersistsZeroTransactions()
    {
        var client = await FamilyMemberClient();
        var file = SbiCsv([.. ValidRows, SbiRow("31 Sept 2026", "TEST BAD DATE", "100.00", "", "89,055.00"), ValidRows[0]]);

        var response = await Upload(client, "Sbi", "statement.csv", file);

        await FileErrorMessages(response); // rejected
        (await PersistedTransactionCount()).Should().Be(0);
    }

    [Fact] // protects against: an error in the very last row being noticed only after earlier rows were saved
    public async Task Upload_MalformedLastRow_ReturnsRejectedAndPersistsZeroTransactions()
    {
        var client = await FamilyMemberClient();
        var file = SbiCsv([.. ValidRows, SbiRow("4 Sep 2026", "TEST BAD AMOUNT", "1,00x.00", "", "88,155.00")]);

        var response = await Upload(client, "Sbi", "statement.csv", file);

        await FileErrorMessages(response); // rejected
        (await PersistedTransactionCount()).Should().Be(0);
    }

    [Fact] // protects against: a valid file being parsed but not (or only partly) stored
    public async Task Upload_AllRowsValid_PersistsEveryRow()
    {
        var client = await FamilyMemberClient();

        var result = await ShouldBeImported(await Upload(client, "Sbi", "statement.csv", SbiCsv(ValidRows)));

        result.RowsParsed.Should().Be(3);
        (await PersistedTransactionCount()).Should().Be(3);
    }

    // Parser-level half of the same rule: what the parser hands back for a file with a bad row (no storage involved).
    [Theory] // protects against: a parser returning the good rows alongside a reject reason, or leaking the narration in it
    [InlineData(0)]
    [InlineData(3)]
    public void Parse_MalformedRowAtAnyPosition_ReturnsRejectedWithNoRows(int badRowIndex)
    {
        const string badNarration = "TEST SECRET NARRATION";
        var rows = ValidRows.ToList();
        rows.Insert(badRowIndex, SbiRow("4 Sep 2026", badNarration, "100.00", "200.00", "1,000.00")); // both Debit and Credit

        var outcome = RegisteredParsers.Parse(Issuer.Sbi, StatementFileFormat.Csv, SbiCsv([.. rows]));

        outcome.IsRejected.Should().BeTrue();
        outcome.Rows.Should().BeEmpty();
        outcome.RejectReason.Should().NotContain(badNarration);
    }
}
