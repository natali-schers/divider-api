using Divider.Data;
using Divider.DTOs.Auth;
using Divider.Exceptions;
using Divider.Mappings;
using Divider.Models;
using Divider.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Divider.Services;

public class AuthService : IAuthService
{
    private readonly DividerDbContext _context;
    private readonly IJwtService _jwtService;
    private readonly TimeProvider _timeProvider;

    public AuthService(DividerDbContext context, IJwtService jwtService, TimeProvider timeProvider)
    {
        _context = context;
        _jwtService = jwtService;
        _timeProvider = timeProvider;
    }

    public async Task<AuthResponseDto> RegisterAsync(RegisterUserDto request, CancellationToken cancellationToken = default)
    {
        var email = NormalizeEmail(request.Email);

        if (await _context.Users.AnyAsync(u => u.Email == email, cancellationToken))
        {
            throw new ConflictException("Já existe uma conta com esse email.");
        }

        var user = new User
        {
            Id = Guid.NewGuid(),
            Name = request.Name.Trim(),
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            CreatedAt = _timeProvider.GetUtcNow().UtcDateTime,
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync(cancellationToken);

        return BuildResponse(user);
    }

    public async Task<AuthResponseDto> LoginAsync(LoginDto request, CancellationToken cancellationToken = default)
    {
        var email = NormalizeEmail(request.Email);

        var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == email, cancellationToken);

        if (user is null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
        {
            throw new UnauthorizedException("Email ou senha inválidos.");
        }

        return BuildResponse(user);
    }

    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    private AuthResponseDto BuildResponse(User user) => new()
    {
        Token = _jwtService.GenerateToken(user),
        User = user.ToDto(),
    };
}
