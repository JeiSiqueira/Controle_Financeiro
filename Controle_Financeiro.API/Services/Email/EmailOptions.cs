namespace Controle_Financeiro.API.Services.Email;

// Seção "Email" da configuração (variáveis Email__* no Docker)
public class EmailOptions
{
    public const string Secao = "Email";

    // Ex.: smtp.hostinger.com. Vazio = envio desligado (o e-mail só é registrado no log)
    public string SmtpHost { get; set; } = string.Empty;

    // 465 = SSL direto; 587 = STARTTLS obrigatório (Brevo); 1025 = Mailpit local, sem TLS
    public int SmtpPort { get; set; } = 465;

    public string SmtpUser { get; set; } = string.Empty;

    public string SmtpPassword { get; set; } = string.Empty;

    // Endereço do remetente. Se vazio, usa o SmtpUser
    public string Remetente { get; set; } = string.Empty;

    public string RemetenteNome { get; set; } = "Controle Financeiro";

    // Endereço do frontend, usado para montar o link do e-mail
    public string FrontendUrl { get; set; } = "http://localhost:5173";

    public bool Habilitado => !string.IsNullOrWhiteSpace(SmtpHost);
}
