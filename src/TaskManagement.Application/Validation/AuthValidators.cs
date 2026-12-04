using System.Net.Mail;
using System.Text.RegularExpressions;
using TaskManagement.Application.Exceptions;

namespace TaskManagement.Application.Validation;

public static class AuthValidators
{
    private static readonly Regex UsernameRegex = new("^[a-zA-Z0-9._-]+$", RegexOptions.Compiled);

    public static void ValidateUsername(string? username)
    {
        if (string.IsNullOrWhiteSpace(username))
        {
            throw new ValidationException("Username is required.");
        }

        if (username.Length is < 3 or > 50)
        {
            throw new ValidationException("Username must be between 3 and 50 characters.");
        }

        if (!UsernameRegex.IsMatch(username))
        {
            throw new ValidationException("Username contains invalid characters.");
        }
    }

    public static void ValidateEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            throw new ValidationException("Email is required.");
        }

        try
        {
            _ = new MailAddress(email);
        }
        catch
        {
            throw new ValidationException("Email format is invalid.");
        }
    }

    public static void ValidatePassword(string? password)
    {
        if (string.IsNullOrWhiteSpace(password))
        {
            throw new ValidationException("Password is required.");
        }

        if (password.Length is < 8 or > 100)
        {
            throw new ValidationException("Password must be between 8 and 100 characters.");
        }
    }
}
