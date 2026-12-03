using System.Threading.Channels;

namespace Controle_Financeiro.API.Services.Email;

// Fila em memória: a requisição só enfileira, o EnvioEmailBackgroundService envia.
// Assim o tempo de resposta não revela se o e-mail existe e uma falha no SMTP
// não derruba a requisição.
public class FilaEmail
{
    private readonly Channel<MensagemEmail> _canal =
        Channel.CreateBounded<MensagemEmail>(new BoundedChannelOptions(100)
        {
            FullMode = BoundedChannelFullMode.DropWrite
        });

    public bool Enfileirar(MensagemEmail mensagem) => _canal.Writer.TryWrite(mensagem);

    public IAsyncEnumerable<MensagemEmail> LerTodasAsync(CancellationToken cancellationToken)
        => _canal.Reader.ReadAllAsync(cancellationToken);
}
