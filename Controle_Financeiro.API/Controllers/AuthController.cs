using Controle_Financeiro.Application.DTOs.Auth;
using Controle_Financeiro.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using System.Security.Claims;

namespace Controle_Financeiro.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterDto dto)
    {
        await _authService.RegisterAsync(dto);

        return Ok(new
        {
            success = true,
            message = "Usuário cadastrado com sucesso."
        });
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginDto dto)
    {
        var response = await _authService.LoginAsync(dto);

        return Ok(new
        {
            success = true,
            message = "Login realizado com sucesso.",
            data = response
        });
    }

    // Resposta sempre igual, exista o e-mail ou não
    [HttpPost("esqueci-senha")]
    [EnableRateLimiting("esqueci-senha")]
    public async Task<IActionResult> EsqueciSenha(EsqueciSenhaDto dto)
    {
        await _authService.SolicitarRedefinicaoSenhaAsync(dto);

        return Ok(new
        {
            success = true,
            message = "Se o e-mail estiver cadastrado, você receberá um link para redefinir a senha em instantes."
        });
    }

    [HttpPost("redefinir-senha")]
    [EnableRateLimiting("redefinir-senha")]
    public async Task<IActionResult> RedefinirSenha(RedefinirSenhaDto dto)
    {
        await _authService.RedefinirSenhaAsync(dto);

        return Ok(new
        {
            success = true,
            message = "Senha redefinida com sucesso. Faça login com a nova senha."
        });
    }

    [Authorize]
    [HttpGet("me")]
    public IActionResult Me()
    {
        var nome = User.FindFirst(ClaimTypes.Name)?.Value;
        var email = User.FindFirst(ClaimTypes.Email)?.Value;
        var id = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        return Ok(new
        {
            success = true,
            data = new
            {
                id,
                nome,
                email
            }
        });
    }
}