using KinAikya.Application.Features.Statements;
using KinAikya.Domain.Statements;

namespace KinAikya.Infrastructure.Statements;

/// <summary>
/// For an issuer that has more than one CSV layout (HDFC and ICICI: savings account and credit card), picks the parser whose
/// header row is in the file (ADR 0013). The upload service still sees one parser per issuer and format.
/// </summary>
public sealed class HeaderDetectingCsvParser(Issuer issuer, params TabularStatementParser[] layouts) : IStatementParser
{
    public Issuer Issuer => issuer;
    public StatementFileFormat Format => StatementFileFormat.Csv;

    public ParseOutcome Parse(Stream content, string? password = null)
    {
        var table = TabularStatementParser.ReadCsv(content);
        if (table is null)
            return ParseOutcome.Rejected("The file could not be read.");

        var layout = layouts.FirstOrDefault(l => l.Recognises(table));
        return layout is null
            ? ParseOutcome.Rejected($"This does not look like an {Issuer} account or credit card statement: no known header row was found.")
            : layout.ParseTable(table);
    }
}
