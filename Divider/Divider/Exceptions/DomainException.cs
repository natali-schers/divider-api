namespace Divider.Exceptions;

/// <summary>
/// Base das exceções de regra de negócio. Cada uma carrega o status HTTP
/// que o <see cref="Infrastructure.DomainExceptionHandler"/> devolve como ProblemDetails.
/// </summary>
public abstract class DomainException(string message, int statusCode) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
}
