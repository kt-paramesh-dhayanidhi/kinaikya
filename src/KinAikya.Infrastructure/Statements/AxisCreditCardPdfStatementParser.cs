using System.Text;
using KinAikya.Application.Features.Statements;
using KinAikya.Domain.Statements;

namespace KinAikya.Infrastructure.Statements;

/// <summary>
/// Axis credit card text PDF. Rebuilds each printed line as fixed-width text, so that columns line up by character position,
/// and hands the lines to <see cref="AxisCreditCardLayoutParser"/>.
/// </summary>
public sealed class AxisCreditCardPdfStatementParser : IStatementParser
{
    /// <summary>Points per character. Narrower than the printed font, so neighbouring words never overlap.</summary>
    private const double PointsPerCharacter = 4;

    public Issuer Issuer => Issuer.Axis;
    public StatementFileFormat Format => StatementFileFormat.Pdf;

    public ParseOutcome Parse(Stream content, string? password = null)
    {
        var text = PdfStatementText.Read(content, password);
        return text.RejectReason is not null
            ? ParseOutcome.Rejected(text.RejectReason)
            : new AxisCreditCardLayoutParser().Parse(text.Lines.Select(ToFixedWidth).ToList());
    }

    private static string ToFixedWidth(IReadOnlyList<PdfWord> words)
    {
        var line = new StringBuilder();
        foreach (var word in words)
        {
            var column = Math.Max((int)Math.Round(word.Left / PointsPerCharacter), line.Length == 0 ? 0 : line.Length + 1);
            line.Append(' ', column - line.Length).Append(word.Text);
        }

        return line.ToString();
    }
}
