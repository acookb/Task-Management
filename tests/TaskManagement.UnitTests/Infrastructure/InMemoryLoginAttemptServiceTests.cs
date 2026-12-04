using FluentAssertions;
using TaskManagement.Application.Abstractions;
using TaskManagement.Infrastructure.Security;

namespace TaskManagement.UnitTests.Infrastructure;

public class InMemoryLoginAttemptServiceTests
{
    private readonly StubClock _clock = new(new DateTime(2026, 3, 15, 12, 0, 0, DateTimeKind.Utc));

    [Fact]
    public void RegisterFailedAttempt_LocksAfterFiveFailures()
    {
        var sut = new InMemoryLoginAttemptService(_clock);

        for (var i = 0; i < 5; i++)
        {
            sut.RegisterFailedAttempt("alice");
        }

        sut.IsLockedOut("alice").Should().BeTrue();
    }

    [Fact]
    public void Reset_ClearsLockout()
    {
        var sut = new InMemoryLoginAttemptService(_clock);
        for (var i = 0; i < 5; i++)
        {
            sut.RegisterFailedAttempt("alice");
        }

        sut.Reset("alice");

        sut.IsLockedOut("alice").Should().BeFalse();
    }

    [Fact]
    public void IsLockedOut_Clears_WhenLockoutExpired()
    {
        var sut = new InMemoryLoginAttemptService(_clock);
        for (var i = 0; i < 5; i++)
        {
            sut.RegisterFailedAttempt("alice");
        }

        _clock.UtcNow = _clock.UtcNow.AddMinutes(6);

        sut.IsLockedOut("alice").Should().BeFalse();
    }

    private sealed class StubClock : IClock
    {
        public StubClock(DateTime utcNow) => UtcNow = utcNow;
        public DateTime UtcNow { get; set; }
    }
}
