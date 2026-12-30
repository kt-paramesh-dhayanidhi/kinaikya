using System.Globalization;
using FluentAssertions;
using KinAikya.Application.Features.Statements;
using KinAikya.Domain.Statements;
using static KinAikya.IntegrationTests.Statements.RegisteredParsers;
using static KinAikya.IntegrationTests.Statements.StatementTestData;

namespace KinAikya.IntegrationTests.Statements;

/// <summary>
/// BR-02 acceptance criterion, "sample statements for each of SBI, HDFC, ICICI, Axis and DBS are parsed": every row of every sample
/// against the answer key, not only its row count. Also BR-07 on the parsed samples: re-uploads and overlaps add no duplicate.
/// </summary>
public sealed class SampleStatementLabelTests
{
    [Theory] // protects against: any row of a real-shaped file losing its date, narration, amount or sign
    [InlineData(Issuer.Sbi, StatementFileFormat.Csv, "sbi_savings.csv")]
    [InlineData(Issuer.Sbi, StatementFileFormat.Pdf, "sbi_savings_text.pdf")]
    [InlineData(Issuer.Hdfc, StatementFileFormat.Csv, "hdfc_savings.csv")]
    [InlineData(Issuer.Hdfc, StatementFileFormat.Csv, "overlap_hdfc_savings_part2.csv")]
    [InlineData(Issuer.Hdfc, StatementFileFormat.Csv, "hdfc_credit_card.csv")]
    [InlineData(Issuer.Icici, StatementFileFormat.Csv, "icici_savings.csv")]
    [InlineData(Issuer.Icici, StatementFileFormat.Csv, "icici_credit_card.csv")]
    [InlineData(Issuer.Axis, StatementFileFormat.Excel, "axis_savings.xlsx")]
    [InlineData(Issuer.Dbs, StatementFileFormat.Csv, "dbs_savings.csv")]
    public void Parse_SampleStatement_MatchesEveryLabelledRow(Issuer issuer, StatementFileFormat format, string file)
    {
        var labelled = File.ReadLines(Path.Combine(RepoRoot, "samples", "statements", "labels.csv"))
            .Skip(1)
            .Select(line => line.Split(','))
            .Where(f => f[0] == file)
            .Select(f =>
            {
                f.Should().HaveCount(9, "a comma inside a label would shift the columns this test reads");
                return (DateOnly.ParseExact(f[2], "yyyy-MM-dd"), f[3], long.Parse(f[4], CultureInfo.InvariantCulture));
            })
            .ToList();
        labelled.Should().NotBeEmpty();

        ParseSample(issuer, format, file).Select(r => (r.Date, r.Narration, r.AmountPaise)).Should().Equal(labelled);
    }

    [Theory] // protects against: a debit/credit or balance column mix-up that the labels alone would not show
    [InlineData(Issuer.Sbi, StatementFileFormat.Csv, "sbi_savings.csv")]
    [InlineData(Issuer.Sbi, StatementFileFormat.Pdf, "sbi_savings_text.pdf")]
    [InlineData(Issuer.Hdfc, StatementFileFormat.Csv, "hdfc_savings.csv")]
    [InlineData(Issuer.Icici, StatementFileFormat.Csv, "icici_savings.csv")]
    [InlineData(Issuer.Axis, StatementFileFormat.Excel, "axis_savings.xlsx")]
    [InlineData(Issuer.Dbs, StatementFileFormat.Csv, "dbs_savings.csv")]
    public void Parse_AccountSample_EachBalanceIsThePreviousBalancePlusTheAmount(Issuer issuer, StatementFileFormat format, string file)
    {
        var rows = ParseSample(issuer, format, file);

        rows.Skip(1).Select(r => r.BalancePaise)
            .Should().Equal(rows.Zip(rows.Skip(1), (previous, row) => previous.BalancePaise + row.AmountPaise));
    }

    [Theory] // protects against: a second upload of the same file adding rows (BR-07: adds zero rows)
    [InlineData(Issuer.Hdfc, StatementFileFormat.Csv, "hdfc_savings.csv")]
    [InlineData(Issuer.Hdfc, StatementFileFormat.Csv, "hdfc_credit_card.csv")]
    [InlineData(Issuer.Sbi, StatementFileFormat.Pdf, "sbi_savings_text.pdf")]
    [InlineData(Issuer.Axis, StatementFileFormat.Excel, "axis_savings.xlsx")]
    public void NewRows_SameSampleUploadedTwice_AddsZeroRows(Issuer issuer, StatementFileFormat format, string file)
    {
        var first = DuplicateFilter.NewRows("member:account", new HashSet<string>(), ParseSample(issuer, format, file));

        var second = DuplicateFilter.NewRows(
            "member:account", first.Select(r => r.Key).ToHashSet(), ParseSample(issuer, format, file));

        first.Should().NotBeEmpty();
        second.Should().BeEmpty();
    }

    [Fact] // protects against: overlapping statements double-counting the shared days (8 repeated rows, 5 new; samples README)
    public void NewRows_OverlappingHdfcStatements_AddsOnlyTheFiveNewRows()
    {
        var part1 = DuplicateFilter.NewRows("member:account", new HashSet<string>(),
            ParseSample(Issuer.Hdfc, StatementFileFormat.Csv, "hdfc_savings.csv"));

        var part2 = DuplicateFilter.NewRows("member:account", part1.Select(r => r.Key).ToHashSet(),
            ParseSample(Issuer.Hdfc, StatementFileFormat.Csv, "overlap_hdfc_savings_part2.csv"));

        part1.Should().HaveCount(19);
        part2.Should().HaveCount(5).And.OnlyContain(r => r.Row.Date >= new DateOnly(2026, 10, 1));
    }

    [Fact] // protects against: an ICICI row with "0.0" on both sides being rejected (zero-amount rows are extracted as they are)
    public void Parse_IciciRowWithZeroOnBothSides_ExtractsZeroAmount()
    {
        var row = ParseAccepted(Issuer.Icici, StatementFileFormat.Csv,
            IciciCsv(IciciRow(1, "02/09/2026", "TEST", "0.0", "0.0", "1000.00"))).Should().ContainSingle().Subject;

        row.AmountPaise.Should().Be(0);
    }

    [Fact] // protects against: the PDF password reaching a log through the record's generated ToString (NFR-03)
    public void UploadStatementRequest_ToString_OmitsThePassword()
    {
        const string marker = "synthetic-marker";

        new UploadStatementRequest("Sbi", "a.pdf", 1, Stream.Null, marker).ToString().Should().NotContain(marker);
    }

    private static IReadOnlyList<ParsedTransaction> ParseSample(Issuer issuer, StatementFileFormat format, string file) =>
        ParseAccepted(issuer, format, ReadRepoFile("samples", "statements", file));
}
