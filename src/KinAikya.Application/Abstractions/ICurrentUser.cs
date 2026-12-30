namespace KinAikya.Application.Abstractions;

/// <summary>The authenticated caller, read from the request's claims principal.</summary>
public interface ICurrentUser
{
    /// <summary>The caller's user id, or null when the request is not authenticated.</summary>
    Guid? UserId { get; }
}
