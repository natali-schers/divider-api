using Divider.DTOs.Auth;
using Divider.Exceptions;
using Divider.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Divider.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService) => _authService = authService;

    [HttpPost("register")]
    public async Task<ActionResult<AuthResponseDto>> Register(RegisterUserDto request)
    {
        var result = await _authService.RegisterAsync(request)
            ?? throw new ConflictException("Já existe uma conta com esse email.");

        return Ok(result);
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponseDto>> Login(LoginDto request)
    {
        var result = await _authService.LoginAsync(request)
            ?? throw new UnauthorizedException("Email ou senha inválidos.");

        return Ok(result);
    }
}
