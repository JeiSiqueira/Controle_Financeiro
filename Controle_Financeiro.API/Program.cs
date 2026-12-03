using Microsoft.EntityFrameworkCore;
using Controle_Financeiro.Infrastructure.Data;
using Controle_Financeiro.Application.Interfaces;
using Controle_Financeiro.Infrastructure.Repositories;
using Controle_Financeiro.Application.Services;
using Controle_Financeiro.API.Middleware;
using Controle_Financeiro.API.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using Microsoft.OpenApi;
using Microsoft.AspNetCore.HttpOverrides;
using System.Threading.RateLimiting;
using Controle_Financeiro.API.Services.Email;

var builder = WebApplication.CreateBuilder(args);

// Serviços
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();


builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Digite: Bearer {seu token JWT}"
    });

    options.AddSecurityRequirement(document =>
    {
        var scheme = new OpenApiSecuritySchemeReference("Bearer", document);

        return new OpenApiSecurityRequirement
        {
            [scheme] = new List<string>()
        };
    });
});

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    var key = builder.Configuration["Jwt:Key"];

    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,

        ValidIssuer = builder.Configuration["Jwt:Issuer"],
        ValidAudience = builder.Configuration["Jwt:Audience"],

        IssuerSigningKey = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(key!)
        )
    };
    options.Events = new JwtBearerEvents
    {
        OnAuthenticationFailed = context =>
        {
            Console.WriteLine("ERRO JWT:");
            Console.WriteLine(context.Exception.Message);

            return Task.CompletedTask;
        }
    };
});
builder.Services.AddHttpContextAccessor();

builder.Services.AddScoped<ITransacaoRepository, TransacaoRepository>();
builder.Services.AddScoped<ITransacaoService, TransacaoService>();

builder.Services.AddScoped<ICategoriaRepository, CategoriaRepository>();
builder.Services.AddScoped<ICategoriaService, CategoriaService>();

builder.Services.AddScoped<IUsuarioRepository, UsuarioRepository>();

//builder.Services.AddScoped<ITransacaoRepository, TransacaoRepository>();
//builder.Services.AddScoped<ITransacaoService, TransacaoService>();

builder.Services.AddScoped<IAuthService, AuthService>();

builder.Services.AddScoped<ITokenService, TokenService>();

builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();

builder.Services.AddScoped<IRelatorioService, RelatorioService>();

builder.Services.AddScoped<RelatorioExcelService>();

// Recuperação de senha: tokens + envio de e-mail em segundo plano (SMTP)
builder.Services.AddScoped<ITokenRedefinicaoSenhaRepository, TokenRedefinicaoSenhaRepository>();
builder.Services.Configure<EmailOptions>(builder.Configuration.GetSection(EmailOptions.Secao));
builder.Services.AddSingleton<FilaEmail>();
builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddHostedService<EnvioEmailBackgroundService>();

// Limite de tentativas por IP nas rotas de recuperação de senha
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, cancellationToken) =>
    {
        context.HttpContext.Response.ContentType = "application/json";
        await context.HttpContext.Response.WriteAsync(
            "{\"message\":\"Muitas tentativas. Aguarde alguns minutos e tente novamente.\"}",
            cancellationToken);
    };

    // Pedidos de link: 5 a cada 15 min por IP (evita spam de e-mails)
    options.AddPolicy("esqueci-senha", httpContext =>
        LimitePorIp(httpContext, permitidas: 5));

    // Troca de senha: 10 a cada 15 min por IP (evita tentar adivinhar tokens)
    options.AddPolicy("redefinir-senha", httpContext =>
        LimitePorIp(httpContext, permitidas: 10));

    static RateLimitPartition<string> LimitePorIp(HttpContext httpContext, int permitidas) =>
        RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "desconhecido",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = permitidas,
                Window = TimeSpan.FromMinutes(15),
                QueueLimit = 0
            });
});

// Em produção a API fica atrás do Caddy: o IP do cliente vem no X-Forwarded-For.
// A API não publica portas, só o Caddy (rede Docker "edge") a alcança.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});


builder.Services.AddDbContext<AppDbContext>(options =>
{
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

    // Database:ServerVersion (ex: "8.4.0-mysql") evita conectar no banco só para
    // detectar a versão — necessário para gerar o bundle de migrations no Docker build.
    var serverVersionConfig = builder.Configuration["Database:ServerVersion"];
    var serverVersion = string.IsNullOrWhiteSpace(serverVersionConfig)
        ? ServerVersion.AutoDetect(connectionString)
        : ServerVersion.Parse(serverVersionConfig);

    options.UseMySql(connectionString, serverVersion);
});

// CORS
// Cors:Origins (ex.: "https://controlefinanceiro.jeimilimendes.com.br", separadas por vírgula)
// restringe as origens permitidas. Sem valor, qualquer origem é aceita (desenvolvimento).
var corsOrigins = (builder.Configuration["Cors:Origins"] ?? "")
    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

builder.Services.AddCors(options =>
{
    options.AddPolicy("Default", policy =>
    {
        if (corsOrigins.Length > 0)
            policy.WithOrigins(corsOrigins);
        else
            policy.AllowAnyOrigin();

        policy.AllowAnyMethod()
              .AllowAnyHeader();
    });
});

var app = builder.Build();

// Aplica migrations pendentes ao iniciar (habilitado via Database__ApplyMigrationsOnStartup=true no Docker)
if (app.Configuration.GetValue<bool>("Database:ApplyMigrationsOnStartup"))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
}

app.UseForwardedHeaders();

// Middleware de tratamento global de exceções
app.UseMiddleware<ExceptionMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("Default");

app.UseHttpsRedirection();

app.UseAuthentication();

app.UseAuthorization();

app.UseRateLimiter();

app.MapControllers();

app.Run();