using TaskManagement.Application.Exceptions;
using TaskManagement.Domain.Enums;

namespace TaskManagement.Application.Validation;

public static class TaskValidators
{
    public static void ValidateTitle(string? title)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ValidationException("Title is required.");
        }

        if (title.Length > 200)
        {
            throw new ValidationException("Title must be at most 200 characters.");
        }
    }

    public static void ValidateDescription(string? description)
    {
        if (description is { Length: > 2000 })
        {
            throw new ValidationException("Description must be at most 2000 characters.");
        }
    }

    public static void ValidateStatus(TaskItemStatus status)
    {
        if (!Enum.IsDefined(status))
        {
            throw new ValidationException("Status is invalid.");
        }
    }
}
