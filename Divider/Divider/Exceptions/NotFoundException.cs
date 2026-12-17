namespace Divider.Exceptions;

/// <summary>
/// O recurso solicitado não existe (404).
/// </summary>
public sealed class NotFoundException(string message)
    : DomainException(message, StatusCodes.Status404NotFound);
