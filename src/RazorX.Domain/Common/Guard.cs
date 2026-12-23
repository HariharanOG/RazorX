namespace RazorX.Domain.Common;

/// <summary>
/// Helpers entities use to enforce their invariants. Each method returns the cleaned-up value
/// (trimmed, null for blanks) or throws a <see cref="DomainException"/>.
/// </summary>
/// <example>
/// <code>FirstName = Guard.Required(firstName, nameof(FirstName), NameMaxLength);</code>
/// </example>
public static class Guard
{
    /// <summary>Ensures a string is present and not too long.</summary>
    /// <param name="value">The raw value.</param>
    /// <param name="name">Property name used in the error message.</param>
    /// <param name="maxLength">Maximum allowed length after trimming.</param>
    /// <returns>The trimmed value.</returns>
    /// <exception cref="DomainException">The value is null/blank or longer than <paramref name="maxLength"/>.</exception>
    public static string Required(string? value, string name, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new DomainException($"{name} is required.");
        }

        return MaxLength(value.Trim(), name, maxLength);
    }

    /// <summary>Normalizes an optional string: blank becomes <c>null</c>, otherwise trimmed and length-checked.</summary>
    /// <param name="value">The raw value.</param>
    /// <param name="name">Property name used in the error message.</param>
    /// <param name="maxLength">Maximum allowed length after trimming.</param>
    /// <returns>The trimmed value, or <c>null</c> if it was null/blank.</returns>
    /// <exception cref="DomainException">The value is longer than <paramref name="maxLength"/>.</exception>
    public static string? Optional(string? value, string name, int maxLength)
    {
        return string.IsNullOrWhiteSpace(value) ? null : MaxLength(value.Trim(), name, maxLength);
    }

    /// <summary>Throws if <paramref name="value"/> exceeds <paramref name="maxLength"/>; otherwise returns it unchanged.</summary>
    private static string MaxLength(string value, string name, int maxLength)
    {
        if (value.Length > maxLength)
        {
            throw new DomainException($"{name} must be {maxLength} characters or fewer.");
        }

        return value;
    }
}
