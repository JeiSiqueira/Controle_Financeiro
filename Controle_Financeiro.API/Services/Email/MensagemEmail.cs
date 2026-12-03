namespace Controle_Financeiro.API.Services.Email;

public record MensagemEmail(
    string ParaNome,
    string ParaEmail,
    string Assunto,
    string Html,
    string Texto,
    // Descrição sem dados sensíveis, usada nos logs
    string Descricao);
