namespace RazorX.Application.Common;

/// <summary>
/// Mutable collector for field-level validation messages, built up by validators and then frozen
/// into a dictionary with <see cref="ToDictionary"/> for <see cref="Result{T}.Invalid"/>.
/// </summary>
/// <remarks>Field names are case-insensitive so "email" and "Email" refer to the same field.</remarks>
public sealed class ValidationErrors
{
    /// <summary>Messages per field. A field can have more than one message.</summary>
    private readonly Dictionary<string, List<string>> _errors = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>True when no errors have been added.</summary>
    public bool IsValid => _errors.Count == 0;

    /// <summary>True if <paramref name="field"/> already has at least one error.</summary>
    /// <param name="field">Input field name, e.g. <c>nameof(ContactInput.Email)</c>.</param>
    public bool Has(string field) => _errors.ContainsKey(field);

    /// <summary>Adds a message for a field.</summary>
    /// <param name="field">Input field name; should match the form field's <c>name</c> attribute.</param>
    /// <param name="message">User-facing message.</param>
    public void Add(string field, string message)
    {
        if (!_errors.TryGetValue(field, out var messages))
        {
            messages = [];
            _errors[field] = messages;
        }

        messages.Add(message);
    }

    /// <summary>Adds <paramref name="message"/> only if it isn't null. Lets validators chain rules that return <c>string?</c>.</summary>
    /// <param name="field">Input field name.</param>
    /// <param name="message">Message, or <c>null</c> when the rule passed.</param>
    public void AddIfNotNull(string field, string? message)
    {
        if (message is not null)
        {
            Add(field, message);
        }
    }

    /// <summary>Returns an immutable snapshot suitable for <see cref="Result{T}.Errors"/>.</summary>
    public IReadOnlyDictionary<string, string[]> ToDictionary() =>
        _errors.ToDictionary(e => e.Key, e => e.Value.ToArray(), StringComparer.OrdinalIgnoreCase);
}
