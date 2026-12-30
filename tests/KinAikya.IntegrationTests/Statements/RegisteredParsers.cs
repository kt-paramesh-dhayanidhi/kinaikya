using FluentAssertions;
using KinAikya.Application.Features.Statements;
using KinAikya.Domain.Statements;
using KinAikya.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace KinAikya.IntegrationTests.Statements;

/// <summary>
/// Reaches parsers only through the existing <see cref="IStatementParser"/> port as wired by AddInfrastructure, picking one the
/// same way StatementService does (first parser matching issuer and format). No concrete parser class is named, so tests for
/// issuers that have no parser yet compile and fail at runtime with "no parser registered".
/// </summary>
internal static class RegisteredParsers
{
    private static readonly IReadOnlyList<IStatementParser> All = Build();

    private static IReadOnlyList<IStatementParser> Build()
    {
        var services = new ServiceCollection();
        services.AddInfrastructure("Data Source=:memory:");
        var provider = services.BuildServiceProvider();
        return provider.GetServices<IStatementParser>().ToList();
    }

    public static IStatementParser For(Issuer issuer, StatementFileFormat format)
    {
        var parser = All.FirstOrDefault(p => p.Issuer == issuer && p.Format == format);
        parser.Should().NotBeNull(
            "BR-02 requires the {0} {1} layout to be handled, but no IStatementParser for it is registered in AddInfrastructure",
            issuer, format);
        return parser!;
    }

    public static ParseOutcome Parse(Issuer issuer, StatementFileFormat format, byte[] content)
    {
        var parser = For(issuer, format);
        using var stream = new MemoryStream(content);
        return parser.Parse(stream);
    }

    /// <summary>Asserts the file was accepted (showing the reject reason if not) and returns its rows.</summary>
    public static IReadOnlyList<ParsedTransaction> ParseAccepted(Issuer issuer, StatementFileFormat format, byte[] content)
    {
        var outcome = Parse(issuer, format, content);
        outcome.IsRejected.Should().BeFalse("the file is valid, but it was rejected with: {0}", outcome.RejectReason);
        return outcome.Rows;
    }

    /// <summary>The four BR-02 fields that are compared across layouts (reference is not part of BR-02).</summary>
    public static (DateOnly Date, string Narration, long AmountPaise, long? BalancePaise) Fields(ParsedTransaction t) =>
        (t.Date, t.Narration, t.AmountPaise, t.BalancePaise);
}
