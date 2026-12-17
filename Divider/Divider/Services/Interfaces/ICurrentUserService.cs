namespace Divider.Services.Interfaces;

/// <summary>
/// Dá acesso ao usuário autenticado na requisição atual.
/// </summary>
public interface ICurrentUserService
{
    /// <summary>
    /// ID do usuário autenticado, lido da claim <c>sub</c> do token.
    /// </summary>
    /// <exception cref="Exceptions.UnauthorizedException">Quando o token não traz um ID válido.</exception>
    Guid UserId { get; }
}
