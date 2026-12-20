using Divider.DTOs.Auth;

namespace Divider.Services.Interfaces;

public interface IAuthService
{
    /// <exception cref="Exceptions.ConflictException">Já existe uma conta com o e-mail.</exception>
    Task<AuthResponseDto> RegisterAsync(RegisterUserDto request, CancellationToken cancellationToken = default);

    /// <exception cref="Exceptions.UnauthorizedException">E-mail ou senha inválidos.</exception>
    Task<AuthResponseDto> LoginAsync(LoginDto request, CancellationToken cancellationToken = default);
}
