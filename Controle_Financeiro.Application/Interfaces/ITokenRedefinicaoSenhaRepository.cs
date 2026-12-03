using Controle_Financeiro.Domain.Entities;

namespace Controle_Financeiro.Application.Interfaces;

public interface ITokenRedefinicaoSenhaRepository
{
    Task AddAsync(TokenRedefinicaoSenha token);

    // Token pelo hash, com o usuário carregado (null se não existir)
    Task<TokenRedefinicaoSenha?> GetByHashAsync(string tokenHash);

    // Data do token mais recente do usuário (para limitar envios seguidos)
    Task<DateTime?> GetUltimoCriadoEmAsync(int usuarioId);

    // Marca como usados todos os tokens ainda válidos do usuário
    Task InvalidarTokensDoUsuarioAsync(int usuarioId, DateTime agora);

    Task SaveChangesAsync();
}
