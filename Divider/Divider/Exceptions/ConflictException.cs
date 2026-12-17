namespace Divider.Exceptions;

/// <summary>
/// A operação conflita com o estado atual dos dados (409).
/// </summary>
public sealed class ConflictException(string message)
    : DomainException(message, StatusCodes.Status409Conflict);
