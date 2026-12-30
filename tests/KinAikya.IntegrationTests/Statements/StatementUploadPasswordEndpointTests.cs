using FluentAssertions;
using static KinAikya.IntegrationTests.Statements.StatementTestData;

namespace KinAikya.IntegrationTests.Statements;

/// <summary>
/// BR-02 password-protected PDFs, through POST /api/v1/statements with a "password" form field (human decision 1).
/// Fixture: tests/Fixtures/tricky/sbi_savings_text_password_protected.pdf, an encrypted copy of
/// samples/statements/sbi_savings_text.pdf (10 rows, 1 Oct to 14 Oct 2026 per samples/statements/labels.csv).
/// "Used once" = not cached between uploads.
/// </summary>
public sealed class StatementUploadPasswordEndpointTests : StatementEndpointTestBase
{
    private const string FileName = "sbi_savings_text_password_protected.pdf";

    /// <summary>Guaranteed to differ from the real one; derived so no password-like literal sits in source.</summary>
    private static string IncorrectPassword => ProtectedPdfPassword + "-wrong";

    [Fact] // protects against: the correct password not being applied, so a protected statement can never be imported
    public async Task Upload_CorrectPassword_ImportsRows()
    {
        var client = await FamilyMemberClient();

        var result = await ShouldBeImported(
            await Upload(client, "Sbi", FileName, PasswordProtectedSbiPdf(), ProtectedPdfPassword));

        result.RowsParsed.Should().Be(10);
        result.PeriodFrom.Should().Be(new DateOnly(2026, 10, 1));
        result.PeriodTo.Should().Be(new DateOnly(2026, 10, 14));
    }

    [Fact] // protects against: a wrong password crashing (500) or producing garbage rows instead of a clear rejection
    public async Task Upload_WrongPassword_ReturnsRejectedWithFileError()
    {
        var client = await FamilyMemberClient();

        var response = await Upload(client, "Sbi", FileName, PasswordProtectedSbiPdf(), IncorrectPassword);

        await ShouldBeRejectedWithFileError(response, "password");
    }

    [Theory] // protects against: a protected PDF without a password (field absent or blank) being misreported or crashing
    [InlineData(null)]
    [InlineData("")]
    public async Task Upload_NoPassword_ReturnsRejectedWithFileError(string? password)
    {
        var client = await FamilyMemberClient();

        var response = await Upload(client, "Sbi", FileName, PasswordProtectedSbiPdf(), password);

        await ShouldBeRejectedWithFileError(response, "password");
    }

    [Fact] // protects against: the password being cached (per user, per file or globally) and reused on a later upload
    public async Task Upload_SecondUploadWithoutPassword_ReturnsRejected()
    {
        var client = await FamilyMemberClient();
        await ShouldBeImported(await Upload(client, "Sbi", FileName, PasswordProtectedSbiPdf(), ProtectedPdfPassword));

        var second = await Upload(client, "Sbi", FileName, PasswordProtectedSbiPdf());

        await ShouldBeRejectedWithFileError(second, "password");
    }

    [Theory] // protects against: echoing the password in a success body or in a rejection message
    [InlineData(true)]
    [InlineData(false)]
    public async Task Upload_Response_NeverContainsPassword(bool correctPassword)
    {
        var client = await FamilyMemberClient();
        var sent = correctPassword ? ProtectedPdfPassword : IncorrectPassword;

        var response = await Upload(client, "Sbi", FileName, PasswordProtectedSbiPdf(), sent);
        var body = await response.Content.ReadAsStringAsync();

        if (correctPassword)
            await ShouldBeImported(response); // must really be the success response, not some other error
        else
            await ShouldBeRejectedWithFileError(response, "password"); // must really be the password rejection

        body.Should().NotContain(sent);
        response.Headers.SelectMany(h => h.Value).Should().NotContain(v => v.Contains(sent));
    }
}
