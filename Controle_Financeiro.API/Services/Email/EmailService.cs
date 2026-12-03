using System.Net;
using Controle_Financeiro.Application.Interfaces;
using Controle_Financeiro.Application.Services;
using Microsoft.Extensions.Options;

namespace Controle_Financeiro.API.Services.Email;

public class EmailService : IEmailService
{
    private readonly FilaEmail _fila;
    private readonly EmailOptions _options;
    private readonly ILogger<EmailService> _logger;
    private readonly IHostEnvironment _environment;

    public EmailService(
        FilaEmail fila,
        IOptions<EmailOptions> options,
        ILogger<EmailService> logger,
        IHostEnvironment environment)
    {
        _fila = fila;
        _options = options.Value;
        _logger = logger;
        _environment = environment;
    }

    public Task EnviarRedefinicaoSenhaAsync(string nome, string email, string token)
    {
        var link = $"{_options.FrontendUrl.TrimEnd('/')}/redefinir-senha?token={Uri.EscapeDataString(token)}";
        var minutos = (int)AuthService.ValidadeTokenRedefinicao.TotalMinutes;

        if (!_options.Habilitado)
        {
            // Sem SMTP configurado: em desenvolvimento mostra o link no log para testes
            if (_environment.IsDevelopment())
                _logger.LogWarning("SMTP não configurado. Link de redefinição para {Email}: {Link}", email, link);
            else
                _logger.LogError("SMTP não configurado (Email__SmtpHost): e-mail de redefinição de senha não enviado.");

            return Task.CompletedTask;
        }

        var nomeHtml = WebUtility.HtmlEncode(nome);
        var linkHtml = WebUtility.HtmlEncode(link);

        var html = $"""
            <!DOCTYPE html>
            <html lang="pt-BR">
            <body style="margin:0;padding:24px;background:#f4f6f8;font-family:Arial,Helvetica,sans-serif;color:#1f2937;">
              <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="max-width:520px;margin:0 auto;background:#ffffff;border-radius:12px;padding:32px;">
                <tr><td>
                  <h1 style="font-size:20px;margin:0 0 16px;">Redefinição de senha</h1>
                  <p style="margin:0 0 12px;">Olá, {nomeHtml}!</p>
                  <p style="margin:0 0 24px;">Recebemos um pedido para redefinir a senha da sua conta no <strong>Controle Financeiro</strong>. Clique no botão abaixo para criar uma nova senha:</p>
                  <p style="margin:0 0 24px;text-align:center;">
                    <a href="{linkHtml}" style="display:inline-block;background:#16a34a;color:#ffffff;text-decoration:none;padding:12px 24px;border-radius:8px;font-weight:bold;">Redefinir minha senha</a>
                  </p>
                  <p style="margin:0 0 12px;font-size:14px;color:#4b5563;">O link vale por {minutos} minutos e só pode ser usado uma vez.</p>
                  <p style="margin:0 0 12px;font-size:14px;color:#4b5563;">Se você não pediu a redefinição, ignore este e-mail: sua senha continua a mesma.</p>
                  <p style="margin:24px 0 0;font-size:12px;color:#9ca3af;word-break:break-all;">Se o botão não funcionar, copie e cole no navegador:<br>{linkHtml}</p>
                </td></tr>
              </table>
            </body>
            </html>
            """;

        var texto = $"""
            Olá, {nome}!

            Recebemos um pedido para redefinir a senha da sua conta no Controle Financeiro.
            Acesse o link abaixo para criar uma nova senha:

            {link}

            O link vale por {minutos} minutos e só pode ser usado uma vez.
            Se você não pediu a redefinição, ignore este e-mail: sua senha continua a mesma.
            """;

        var enfileirado = _fila.Enfileirar(new MensagemEmail(
            nome, email, "Redefinição de senha - Controle Financeiro", html, texto,
            "redefinição de senha"));

        if (!enfileirado)
            _logger.LogError("Fila de e-mails cheia: e-mail de redefinição de senha descartado.");

        return Task.CompletedTask;
    }
}
