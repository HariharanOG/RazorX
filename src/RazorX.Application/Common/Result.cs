using System.Diagnostics.CodeAnalysis;

namespace RazorX.Application.Common;

/// <summary>
/// The outcome of a use case: either a value, validation errors, or "not found".
/// </summary>
/// <remarks>
/// Expected failures are returned as values instead of thrown as exceptions. That makes them cheap,
/// visible in the method signature, and easy for the presentation layer to turn into the right
/// hypermedia response (e.g. re-render the form with a 422). Exceptions are reserved for bugs and
/// infrastructure failures.
/// </remarks>
/// <example>
/// <code>
/// var result = await contacts.CreateAsync(input);
/// if (!result.IsSuccess) return Fragment.Render&lt;ContactForm&gt;(new { Input = input, result.Errors }, 422);
/// var created = result.Value; // not null here, thanks to [MemberNotNullWhen]
/// </code>
/// </example>
/// <typeparam name="T">Type of the success value.</typeparam>
public sealed class Result<T>
{
    /// <summary>Shared empty, case-insensitive error dictionary used for non-validation results.</summary>
    private static readonly IReadOnlyDictionary<string, string[]> NoErrors =
        new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);

    /// <summary>Use the static factory methods instead.</summary>
    private Result(ResultStatus status, T? value, IReadOnlyDictionary<string, string[]>? errors)
    {
        Status = status;
        Value = value;
        Errors = errors ?? NoErrors;
    }

    /// <summary>Which outcome this is.</summary>
    public ResultStatus Status { get; }

    /// <summary>The success value. Only set when <see cref="IsSuccess"/> is true.</summary>
    public T? Value { get; }

    /// <summary>
    /// Validation messages keyed by input field name (case-insensitive), e.g. <c>Errors["Email"]</c>.
    /// Empty unless <see cref="Status"/> is <see cref="ResultStatus.Invalid"/>.
    /// </summary>
    public IReadOnlyDictionary<string, string[]> Errors { get; }

    /// <summary>True when <see cref="Status"/> is <see cref="ResultStatus.Ok"/>. Tells the compiler <see cref="Value"/> is non-null.</summary>
    [MemberNotNullWhen(true, nameof(Value))]
    public bool IsSuccess => Status == ResultStatus.Ok;

    /// <summary>Creates a successful result.</summary>
    /// <param name="value">The value produced by the use case.</param>
    public static Result<T> Success(T value) => new(ResultStatus.Ok, value, null);

    /// <summary>Creates a validation-failure result.</summary>
    /// <param name="errors">Messages keyed by field name.</param>
    public static Result<T> Invalid(IReadOnlyDictionary<string, string[]> errors) => new(ResultStatus.Invalid, default, errors);

    /// <summary>Creates a "target does not exist" result.</summary>
    public static Result<T> NotFound() => new(ResultStatus.NotFound, default, null);
}
