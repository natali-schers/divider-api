using System.IdentityModel.Tokens.Jwt;
using Divider.Exceptions;
using Divider.Services.Interfaces;

namespace Divider.Services;

public sealed class CurrentUserService(IHttpContextAccessor httpContextAccessor) : ICurrentUserService
{
    public Guid UserId
    {
        get
        {
            var userIdClaim = httpContextAccessor.HttpContext?.User
                .FindFirst(JwtRegisteredClaimNames.Sub)?.Value;

            if (!Guid.TryParse(userIdClaim, out var userId))
            {
                throw new UnauthorizedException("Token inválido: ID de usuário não encontrado.");
            }

            return userId;
        }
    }
}
