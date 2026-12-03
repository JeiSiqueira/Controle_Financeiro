using System.Security.Cryptography;
using System.Text;
using Controle_Financeiro.Application.DTOs.Auth;
using Controle_Financeiro.Application.Exceptions;
using Controle_Financeiro.Application.Interfaces;
using Controle_Financeiro.Domain.Entities;

namespace Controle_Financeiro.Application.Services;

public class AuthService : IAuthService
{
    // Validade do link de redefinição de senha
    public static readonly TimeSpan ValidadeTokenRedefinicao = TimeSpan.FromMinutes(30);

    // Intervalo mínimo entre dois e-mails de redefinição para o mesmo usuário
    private static readonly TimeSpan IntervaloEntreEnvios = TimeSpan.FromMinutes(2);

    private const int TamanhoMinimoSenha = 6;

    private const string MensagemTokenInvalido =
        "Link inválido ou expirado. Solicite uma nova redefinição de senha.";

    private readonly IUsuarioRepository _usuarioRepository;
    private readonly ITokenService _tokenService;
    private readonly ITokenRedefinicaoSenhaRepository _tokenRedefinicaoRepository;
    private readonly IEmailService _emailService;

    public AuthService(
        IUsuarioRepository usuarioRepository,
        ITokenService tokenService,
        ITokenRedefinicaoSenhaRepository tokenRedefinicaoRepository,
        IEmailService emailService)

    {
        _usuarioRepository = usuarioRepository;
        _tokenService = tokenService;
        _tokenRedefinicaoRepository = tokenRedefinicaoRepository;
        _emailService = emailService;
    }


    public async Task RegisterAsync(RegisterDto dto)
    {
        var usuarioExistente = await _usuarioRepository.GetByEmailAsync(dto.Email);

        if (usuarioExistente != null)
            throw new RegraDeNegocioException("Já existe um usuário com este e-mail.");

        var usuario = new Usuario
        {
            Nome = dto.Nome,
            Email = dto.Email,
            Senha = BCrypt.Net.BCrypt.HashPassword(dto.Senha),
            DataCadastro = DateTime.Now
        };

        await _usuarioRepository.AddAsync(usuario);
    }

    public async Task<LoginResponseDto> LoginAsync(LoginDto dto)
    {
        var usuario = await _usuarioRepository.GetByEmailAsync(dto.Email);

        if (usuario == null)
            throw new RegraDeNegocioException("E-mail ou senha inválidos.");

        bool senhaValida = BCrypt.Net.BCrypt.Verify(dto.Senha, usuario.Senha);

        if (!senhaValida)
            throw new RegraDeNegocioException("E-mail ou senha inválidos.");

        return new LoginResponseDto
        {
            Token = _tokenService.GenerateToken(usuario)
        };
    }

    public async Task SolicitarRedefinicaoSenhaAsync(EsqueciSenhaDto dto)
    {
        var email = dto.Email?.Trim() ?? string.Empty;

        if (string.IsNullOrEmpty(email))
            throw new RegraDeNegocioException("Informe o e-mail.");

        var usuario = await _usuarioRepository.GetByEmailAsync(email);

        // E-mail não cadastrado: termina sem erro, a resposta ao usuário é a mesma
        if (usuario == null)
            return;

        var agora = DateTime.UtcNow;

        // Evita disparar vários e-mails seguidos para a mesma pessoa
        var ultimoEnvio = await _tokenRedefinicaoRepository.GetUltimoCriadoEmAsync(usuario.Id);
        if (ultimoEnvio.HasValue && agora - ultimoEnvio.Value < IntervaloEntreEnvios)
            return;

        // Só o link mais recente vale
        await _tokenRedefinicaoRepository.InvalidarTokensDoUsuarioAsync(usuario.Id, agora);

        var token = GerarToken();

        await _tokenRedefinicaoRepository.AddAsync(new TokenRedefinicaoSenha
        {
            UsuarioId = usuario.Id,
            TokenHash = CalcularHash(token),
            CriadoEm = agora,
            ExpiraEm = agora.Add(ValidadeTokenRedefinicao)
        });

        await _tokenRedefinicaoRepository.SaveChangesAsync();

        await _emailService.EnviarRedefinicaoSenhaAsync(usuario.Nome, usuario.Email, token);
    }

    public async Task RedefinirSenhaAsync(RedefinirSenhaDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Token))
            throw new RegraDeNegocioException(MensagemTokenInvalido);

        if (string.IsNullOrEmpty(dto.NovaSenha) || dto.NovaSenha.Length < TamanhoMinimoSenha)
            throw new RegraDeNegocioException(
                $"A senha deve ter pelo menos {TamanhoMinimoSenha} caracteres.");

        var registro = await _tokenRedefinicaoRepository.GetByHashAsync(CalcularHash(dto.Token.Trim()));
        var agora = DateTime.UtcNow;

        if (registro == null || registro.UsadoEm != null || registro.ExpiraEm <= agora)
            throw new RegraDeNegocioException(MensagemTokenInvalido);

        registro.Usuario.Senha = BCrypt.Net.BCrypt.HashPassword(dto.NovaSenha);

        // Invalida este e qualquer outro link pendente do usuário
        await _tokenRedefinicaoRepository.InvalidarTokensDoUsuarioAsync(registro.UsuarioId, agora);
        registro.UsadoEm = agora;

        await _tokenRedefinicaoRepository.SaveChangesAsync();
    }

    // 32 bytes aleatórios em Base64 URL-safe (vai no link do e-mail)
    private static string GerarToken()
    {
        return Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }

    private static string CalcularHash(string token)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    }
}