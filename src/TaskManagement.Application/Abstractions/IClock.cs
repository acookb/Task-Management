namespace TaskManagement.Application.Abstractions;

public interface IClock
{
    DateTime UtcNow { get; }
}
