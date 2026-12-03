namespace Controle_Financeiro.Domain.Entities;

// Token de uso único para redefinir a senha. Só o hash (SHA-256) é gravado:
// quem tiver acesso ao banco não consegue usar os links já enviados.
public class TokenRedefinicaoSenha
{
    public int Id { get; set; }

    public int UsuarioId { get; set; }

    public Usuario Usuario { get; set; } = null!;

    public string TokenHash { get; set; } = string.Empty;

    public DateTime CriadoEm { get; set; }

    public DateTime ExpiraEm { get; set; }

    public DateTime? UsadoEm { get; set; }
}
