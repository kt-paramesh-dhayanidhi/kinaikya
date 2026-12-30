using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace KinAikya.Api.Auth;

/// <summary>
/// TEMPORARY, Development/Testing only: turns an "X-User-Id: &lt;guid&gt;" header into a claims principal.
/// Replaced by JWT bearer in the Login slice. Never registered in other environments.
/// </summary>
public sealed class DevHeaderAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "DevHeader";
    public const string HeaderName = "X-User-Id";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(HeaderName, out var raw))
            return Task.FromResult(AuthenticateResult.NoResult());

        if (!Guid.TryParse(raw.ToString(), out var userId) || userId == Guid.Empty)
            return Task.FromResult(AuthenticateResult.Fail($"Invalid {HeaderName} header."));

        var identity = new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, userId.ToString())], SchemeName);
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName);
        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}
