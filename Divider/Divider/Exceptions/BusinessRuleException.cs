namespace Divider.Exceptions;

/// <summary>
/// A requisição viola uma regra de negócio (400).
/// </summary>
public sealed class BusinessRuleException(string message)
    : DomainException(message, StatusCodes.Status400BadRequest);
