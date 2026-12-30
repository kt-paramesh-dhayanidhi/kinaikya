using System.Security.Claims;
using KinAikya.Application.Abstractions;

namespace KinAikya.Api.Auth;

/// <summary>Reads the caller from the authenticated principal's NameIdentifier claim.</summary>
public sealed class ClaimsCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    public Guid? UserId
    {
        get
        {
            var principal = accessor.HttpContext?.User;
            if (principal?.Identity?.IsAuthenticated != true) return null;
            return Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
        }
    }
}
