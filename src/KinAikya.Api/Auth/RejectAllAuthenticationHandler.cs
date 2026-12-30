using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace KinAikya.Api.Auth;

/// <summary>
/// TEMPORARY, every environment except Development/Testing: authenticates nobody, so the default challenge
/// returns 401 instead of a 500 from a missing scheme. Replaced by JWT bearer in the Login slice.
/// </summary>
public sealed class RejectAllAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "RejectAll";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync() =>
        Task.FromResult(AuthenticateResult.NoResult());
}
