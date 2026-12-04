namespace TaskManagement.Application.Exceptions;

public sealed class TooManyRequestsException : AppException
{
    public TooManyRequestsException(string message)
        : base(message, 429)
    {
    }
}
