namespace Divider.Exceptions;

/// <summary>
/// O usuário está autenticado, mas não tem acesso ao recurso (403).
/// </summary>
public sealed class ForbiddenException(string message)
    : DomainException(message, StatusCodes.Status403Forbidden);
