namespace RazorX.Application.Common;

/// <summary>
/// The possible outcomes of a use case. The Web layer maps each to an HTTP response:
/// <see cref="Ok"/> → 200/204, <see cref="Invalid"/> → 422 + form with errors, <see cref="NotFound"/> → 404.
/// </summary>
public enum ResultStatus
{
    /// <summary>The operation succeeded; <c>Result.Value</c> is set.</summary>
    Ok,

    /// <summary>Input failed validation; <c>Result.Errors</c> holds messages per field.</summary>
    Invalid,

    /// <summary>The entity the operation targeted does not exist.</summary>
    NotFound,
}
