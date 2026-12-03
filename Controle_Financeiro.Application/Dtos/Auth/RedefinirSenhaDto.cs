namespace Controle_Financeiro.Application.DTOs.Auth;

public class RedefinirSenhaDto
{
    public string Token { get; set; } = string.Empty;

    public string NovaSenha { get; set; } = string.Empty;
}
