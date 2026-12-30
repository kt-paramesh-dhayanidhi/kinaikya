using System.Globalization;
using FluentAssertions;
using KinAikya.Domain.Statements;
using static KinAikya.IntegrationTests.Statements.RegisteredParsers;
using static KinAikya.IntegrationTests.Statements.StatementTestData;

namespace KinAikya.IntegrationTests.Statements;

/// <summary>BR-02 for the Axis credit card text PDF, including narrations that wrap onto a second line (risk R-02).</summary>
public sealed class AxisCreditCardPdfTests
{
    private static readonly List<string[]> Expected = File
        .ReadAllLines(Path.Combine(RepoRoot, "tests", "Fixtures", "tricky", "axis_cc_wrapped.expected.csv"))
        .Skip(1)
        .Select(line => line.Split(','))
        .ToList();

    [Fact] // protects against: rows being lost, split or merged when a narration wraps
    public void Parse_AxisCreditCardPdf_ExtractsEveryDateAndNarration()
    {
        var rows = ParseAccepted(Issuer.Axis, StatementFileFormat.Pdf, Pdf());

        rows.Select(r => (r.Date, r.Narration))
            .Should().Equal(Expected.Select(e => (DateOnly.ParseExact(e[2], "yyyy-MM-dd"), e[3])));
    }

    [Fact] // protects against: a wrapped narration moving an amount into the other column (spend counted as a refund)
    public void Parse_AxisCreditCardPdf_WrappedNarrationsKeepDebitAndCredit()
    {
        var rows = ParseAccepted(Issuer.Axis, StatementFileFormat.Pdf, Pdf());

        rows.Select((r, i) => $"row {i + 1}: {r.AmountPaise}")
            .Should().Equal(Expected.Select(e => $"row {e[1]}: {long.Parse(e[4], CultureInfo.InvariantCulture)}"));
    }

    private static byte[] Pdf() => ReadRepoFile("tests", "Fixtures", "tricky", "axis_cc_wrapped.pdf");
}
