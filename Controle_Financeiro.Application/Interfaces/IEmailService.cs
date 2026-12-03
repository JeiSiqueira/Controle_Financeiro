namespace Controle_Financeiro.Application.Interfaces;

public interface IEmailService
{
    // Envia o e-mail com o link de redefinição de senha.
    // A implementação coloca o envio em fila: a requisição não espera o SMTP.
    Task EnviarRedefinicaoSenhaAsync(string nome, string email, string token);
}
