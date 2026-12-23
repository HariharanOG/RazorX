namespace RazorX.Domain.Common;

/// <summary>
/// Thrown when an operation would break a business rule (an invariant) of an entity.
/// </summary>
/// <remarks>
/// This is a "should never happen" safety net: the Application layer validates user input first and
/// returns friendly errors, so a <see cref="DomainException"/> reaching the user indicates a bug
/// (e.g. a use case that forgot to validate).
/// </remarks>
/// <param name="message">Description of the rule that was broken.</param>
public sealed class DomainException(string message) : Exception(message);
