namespace Divider.Exceptions;

/// <summary>
/// O usuário não está autenticado ou as credenciais são inválidas (401).
/// </summary>
public sealed class UnauthorizedException(string message)
    : DomainException(message, StatusCodes.Status401Unauthorized);
