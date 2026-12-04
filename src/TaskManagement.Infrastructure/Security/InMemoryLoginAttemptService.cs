using System.Collections.Concurrent;
using TaskManagement.Application.Abstractions;

namespace TaskManagement.Infrastructure.Security;

public sealed class InMemoryLoginAttemptService : ILoginAttemptService
{
    private const int MaxFailedAttempts = 5;
    private static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(5);

    private readonly ConcurrentDictionary<string, AttemptState> _attempts = new(StringComparer.OrdinalIgnoreCase);
    private readonly IClock _clock;

    public InMemoryLoginAttemptService(IClock clock)
    {
        _clock = clock;
    }

    public bool IsLockedOut(string username)
    {
        var key = Normalize(username);
        if (!_attempts.TryGetValue(key, out var state))
        {
            return false;
        }

        if (state.LockoutEndUtc is { } lockoutEnd && lockoutEnd > _clock.UtcNow)
        {
            return true;
        }

        if (state.LockoutEndUtc is { } ended && ended <= _clock.UtcNow)
        {
            _attempts.TryRemove(key, out _);
        }

        return false;
    }

    public void RegisterFailedAttempt(string username)
    {
        var key = Normalize(username);
        _attempts.AddOrUpdate(
            key,
            _ => new AttemptState(1, null),
            (_, current) =>
            {
                if (current.LockoutEndUtc is { } lockoutEnd && lockoutEnd > _clock.UtcNow)
                {
                    return current;
                }

                var failures = current.FailedCount + 1;
                DateTime? newLockout = failures >= MaxFailedAttempts
                    ? _clock.UtcNow.Add(LockoutDuration)
                    : null;
                return new AttemptState(failures, newLockout);
            });
    }

    public void Reset(string username)
    {
        _attempts.TryRemove(Normalize(username), out _);
    }

    private static string Normalize(string username) => username.Trim();

    private sealed record AttemptState(int FailedCount, DateTime? LockoutEndUtc);
}
