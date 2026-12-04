namespace TaskManagement.Application.Abstractions;

public interface ILoginAttemptService
{
    bool IsLockedOut(string username);
    void RegisterFailedAttempt(string username);
    void Reset(string username);
}
