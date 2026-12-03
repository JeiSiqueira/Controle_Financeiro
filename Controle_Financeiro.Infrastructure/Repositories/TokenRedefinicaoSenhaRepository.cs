using Controle_Financeiro.Application.Interfaces;
using Controle_Financeiro.Domain.Entities;
using Controle_Financeiro.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Controle_Financeiro.Infrastructure.Repositories;

public class TokenRedefinicaoSenhaRepository : ITokenRedefinicaoSenhaRepository
{
    private readonly AppDbContext _context;

    public TokenRedefinicaoSenhaRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(TokenRedefinicaoSenha token)
    {
        await _context.TokensRedefinicaoSenha.AddAsync(token);
    }

    public async Task<TokenRedefinicaoSenha?> GetByHashAsync(string tokenHash)
    {
        return await _context.TokensRedefinicaoSenha
            .Include(t => t.Usuario)
            .FirstOrDefaultAsync(t => t.TokenHash == tokenHash);
    }

    public async Task<DateTime?> GetUltimoCriadoEmAsync(int usuarioId)
    {
        return await _context.TokensRedefinicaoSenha
            .Where(t => t.UsuarioId == usuarioId)
            .MaxAsync(t => (DateTime?)t.CriadoEm);
    }

    public async Task InvalidarTokensDoUsuarioAsync(int usuarioId, DateTime agora)
    {
        var tokens = await _context.TokensRedefinicaoSenha
            .Where(t => t.UsuarioId == usuarioId && t.UsadoEm == null && t.ExpiraEm > agora)
            .ToListAsync();

        foreach (var token in tokens)
            token.UsadoEm = agora;
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}
