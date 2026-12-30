using UglyToad.PdfPig;
using UglyToad.PdfPig.Exceptions;

namespace KinAikya.Infrastructure.Statements;

/// <summary>A word on a PDF page with its horizontal position in points.</summary>
internal sealed record PdfWord(string Text, double Left, double Right)
{
    public double Centre => (Left + Right) / 2;
}

/// <summary>
/// Extracts printed lines from a text PDF: words left to right, lines top to bottom, page after page. Either the lines or a
/// reject reason, never both. Images are not read: a scanned statement is rejected (BR-02).
/// </summary>
internal sealed class PdfStatementText
{
    /// <summary>Words whose baselines are this close (points) are on the same printed line.</summary>
    private const double SameLineTolerance = 2;

    /// <summary>Far more than a statement needs; bounds the work one upload can cause.</summary>
    private const int MaxPages = 200;

    private const string ScannedReason =
        "This PDF has a page that is a scanned image with no text to read. Download the text PDF, CSV or Excel statement from the bank.";

    private PdfStatementText(IReadOnlyList<IReadOnlyList<PdfWord>> lines, string? rejectReason)
    {
        Lines = lines;
        RejectReason = rejectReason;
    }

    public IReadOnlyList<IReadOnlyList<PdfWord>> Lines { get; }
    public string? RejectReason { get; }

    /// <param name="content">The PDF.</param>
    /// <param name="password">Used to open this file only; never stored, logged or put in a reject reason (NFR-03).</param>
    public static PdfStatementText Read(Stream content, string? password)
    {
        try
        {
            using var buffer = new MemoryStream();
            content.CopyTo(buffer);

            var options = new ParsingOptions { UseLenientParsing = false };
            if (!string.IsNullOrEmpty(password))
                options.Password = password;

            using var document = PdfDocument.Open(buffer.ToArray(), options);
            if (document.NumberOfPages > MaxPages)
                return Rejected($"The PDF has more than {MaxPages} pages.");

            var lines = new List<IReadOnlyList<PdfWord>>();
            foreach (var page in document.GetPages())
            {
                var pageLines = LinesOf(page.GetWords()).ToList();
                // One scanned page among text pages would lose that page's transactions without anyone noticing.
                if (pageLines.Count == 0 && page.NumberOfImages > 0)
                    return Rejected(ScannedReason);
                lines.AddRange(pageLines);
            }

            return lines.Count == 0
                ? Rejected("The PDF has no text to read.")
                : new PdfStatementText(lines, null);
        }
        catch (PdfDocumentEncryptedException)
        {
            return Rejected(string.IsNullOrEmpty(password)
                ? "This PDF is protected. Enter its password and upload it again."
                : "The password did not open this PDF.");
        }
        catch (Exception)
        {
            // A damaged file makes the PDF library throw many different exception types. The upload boundary turns all of them into
            // one rejection; the exception is not logged because its message can quote file content.
            return Rejected("The PDF could not be read. It may be damaged or incomplete.");
        }
    }

    private static PdfStatementText Rejected(string reason) => new([], reason);

    private static IEnumerable<IReadOnlyList<PdfWord>> LinesOf(IEnumerable<UglyToad.PdfPig.Content.Word> words)
    {
        var line = new List<PdfWord>();
        var lineBaseline = double.NaN;
        foreach (var word in words.OrderByDescending(w => w.Letters[0].StartBaseLine.Y))
        {
            var baseline = word.Letters[0].StartBaseLine.Y;
            if (line.Count > 0 && lineBaseline - baseline > SameLineTolerance)
            {
                yield return line.OrderBy(w => w.Left).ToList();
                line = [];
            }

            if (line.Count == 0)
                lineBaseline = baseline;
            line.Add(new PdfWord(word.Text, word.BoundingBox.Left, word.BoundingBox.Right));
        }

        if (line.Count > 0)
            yield return line.OrderBy(w => w.Left).ToList();
    }
}
