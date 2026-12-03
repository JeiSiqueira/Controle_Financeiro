using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace Controle_Financeiro.API.Services.Email;

// Consome a FilaEmail e envia cada mensagem por SMTP
public class EnvioEmailBackgroundService : BackgroundService
{
    private readonly FilaEmail _fila;
    private readonly EmailOptions _options;
    private readonly ILogger<EnvioEmailBackgroundService> _logger;

    public EnvioEmailBackgroundService(
        FilaEmail fila,
        IOptions<EmailOptions> options,
        ILogger<EnvioEmailBackgroundService> logger)
    {
        _fila = fila;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var mensagem in _fila.LerTodasAsync(stoppingToken))
        {
            try
            {
                await EnviarAsync(mensagem, stoppingToken);
                _logger.LogInformation("E-mail de {Descricao} enviado.", mensagem.Descricao);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                // O token não vai para o log (só o tipo do e-mail e o erro do SMTP)
                _logger.LogError(ex, "Falha ao enviar e-mail de {Descricao}.", mensagem.Descricao);
            }
        }
    }

    private async Task EnviarAsync(MensagemEmail mensagem, CancellationToken cancellationToken)
    {
        var remetente = string.IsNullOrWhiteSpace(_options.Remetente) ? _options.SmtpUser : _options.Remetente;

        var mime = new MimeMessage();
        mime.From.Add(new MailboxAddress(_options.RemetenteNome, remetente));
        mime.To.Add(new MailboxAddress(mensagem.ParaNome, mensagem.ParaEmail));
        mime.Subject = mensagem.Assunto;
        mime.Body = new BodyBuilder
        {
            HtmlBody = mensagem.Html,
            TextBody = mensagem.Texto
        }.ToMessageBody();

        var seguranca = _options.SmtpPort == 465
            ? SecureSocketOptions.SslOnConnect
            : _options.SmtpPort == 1025
                ? SecureSocketOptions.None            // Mailpit local (sem TLS)
                : SecureSocketOptions.StartTls;      // 587: exige STARTTLS

        using var smtp = new SmtpClient { Timeout = 30_000 };
        await smtp.ConnectAsync(_options.SmtpHost, _options.SmtpPort, seguranca, cancellationToken);

        if (!string.IsNullOrEmpty(_options.SmtpUser))
            await smtp.AuthenticateAsync(_options.SmtpUser, _options.SmtpPassword, cancellationToken);

        await smtp.SendAsync(mime, cancellationToken);
        await smtp.DisconnectAsync(true, cancellationToken);
    }
}
