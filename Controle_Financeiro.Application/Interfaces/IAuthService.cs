using Controle_Financeiro.Application.DTOs.Auth;

namespace Controle_Financeiro.Application.Interfaces;

public interface IAuthService
{
    Task RegisterAsync(RegisterDto dto);

    Task<LoginResponseDto> LoginAsync(LoginDto dto);

    // Gera o token e envia o e-mail, se o e-mail estiver cadastrado.
    // Não informa se o e-mail existe (evita descobrir quem tem conta).
    Task SolicitarRedefinicaoSenhaAsync(EsqueciSenhaDto dto);

    Task RedefinirSenhaAsync(RedefinirSenhaDto dto);
}
