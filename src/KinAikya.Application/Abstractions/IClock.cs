namespace KinAikya.Application.Abstractions;

public interface IClock
{
    /// <summary>Current time, <see cref="DateTimeKind.Utc"/>.</summary>
    DateTime UtcNow { get; }
}
