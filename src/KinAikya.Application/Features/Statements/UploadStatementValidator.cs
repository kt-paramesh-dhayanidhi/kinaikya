using FluentValidation;
using KinAikya.Domain.Statements;

namespace KinAikya.Application.Features.Statements;

/// <summary>Problems with the uploaded file are all reported under the form field "file", like a parser rejection.</summary>
public sealed class UploadStatementValidator : AbstractValidator<UploadStatementRequest>
{
    /// <summary>Proposed limit (NFR "type and size checks"); the owner confirms the number.</summary>
    public const long MaxFileBytes = 10 * 1024 * 1024;

    private const string FileField = "file";

    public UploadStatementValidator()
    {
        RuleFor(x => x.Issuer)
            .Must(i => IssuerParsing.TryParse(i, out _))
            .WithMessage("Issuer must be one of: Sbi, Hdfc, Icici, Axis, Dbs.");

        RuleFor(x => x.FileName)
            .Must(n => IssuerParsing.TryGetFormat(n, out _))
            .WithMessage("Unsupported file type: upload a .csv, .xlsx or .pdf statement.")
            .OverridePropertyName(FileField);

        RuleFor(x => x.Length)
            .GreaterThan(0).WithMessage("The file is empty.")
            .LessThanOrEqualTo(MaxFileBytes).WithMessage("The file is larger than 10 MB.")
            .OverridePropertyName(FileField);
    }
}

internal static class IssuerParsing
{
    public static bool TryParse(string? text, out Issuer issuer) =>
        Enum.TryParse(text, ignoreCase: true, out issuer)
        && Enum.IsDefined(issuer)
        && text is not null
        && !text.Contains(',')            // "Sbi,Hdfc" would parse as a combined flag value
        && !int.TryParse(text, out _);    // "1" would parse as an enum number

    public static bool TryGetFormat(string? fileName, out StatementFileFormat format)
    {
        var extension = Path.GetExtension(fileName ?? "").ToLowerInvariant();
        switch (extension)
        {
            case ".csv": format = StatementFileFormat.Csv; return true;
            case ".xlsx": format = StatementFileFormat.Excel; return true;
            case ".pdf": format = StatementFileFormat.Pdf; return true;
            default: format = default; return false;
        }
    }
}
