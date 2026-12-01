using System.Reflection;
using System.Threading.RateLimiting;
using EsgAgua.Api.Models;
using EsgAgua.Api.Services.Autenticacao;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

namespace EsgAgua.Api.Infraestrutura;

/// <summary>Autenticação JWT, rate limit do login e Swagger com o botão Authorize.</summary>
public static class ConfiguracaoSeguranca
{
    public const string PoliticaLogin = "login";

    public static IServiceCollection AddSegurancaJwt(this IServiceCollection services, IConfiguration configuration)
    {
        // Valida a chave ao subir: sem chave (ou chave curta) a API nem inicia, com mensagem clara.
        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.Secao))
            .Validate(o => System.Text.Encoding.UTF8.GetByteCount(o.Chave) >= JwtOptions.TamanhoMinimoChaveBytes,
                $"Configure Jwt:Chave com pelo menos {JwtOptions.TamanhoMinimoChaveBytes} bytes " +
                "(em Docker/produção: variável de ambiente Jwt__Chave).")
            .Validate(o => o.ExpiracaoMinutos is > 0 and <= 24 * 60, "Jwt:ExpiracaoMinutos deve estar entre 1 e 1440.")
            .ValidateOnStart();

        services.AddScoped<ITokenService, TokenService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IPasswordHasher<Usuario>, PasswordHasher<Usuario>>();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();

        // Parâmetros de validação lidos do JwtOptions na hora de usar (e não na hora de registrar),
        // assim os testes conseguem trocar a chave pela configuração.
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>>((bearer, jwtOptions) =>
            {
                var jwt = jwtOptions.Value;
                bearer.MapInboundClaims = false; // mantém "sub" e "role" como estão no token
                bearer.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwt.Emissor,
                    ValidateAudience = true,
                    ValidAudience = jwt.Audiencia,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = TokenService.CriarChave(jwt.Chave),
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromSeconds(30),
                    NameClaimType = ClaimsToken.Nome,
                    RoleClaimType = ClaimsToken.Perfil
                };
            });

        services.AddAuthorization();

        // Rate limit do login: N tentativas por minuto por IP. Acima disso, 429.
        // O limite é lido da configuração na hora da requisição (e não aqui), para os testes poderem trocá-lo.
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(PoliticaLogin, httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    httpContext.Connection.RemoteIpAddress?.ToString() ?? "desconhecido",
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = httpContext.RequestServices.GetRequiredService<IConfiguration>()
                            .GetValue("Seguranca:LoginTentativasPorMinuto", 5),
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0
                    }));
            options.OnRejected = async (contexto, ct) =>
            {
                contexto.HttpContext.Response.Headers.RetryAfter = "60";
                await contexto.HttpContext.RequestServices.GetRequiredService<IProblemDetailsService>()
                    .WriteAsync(new ProblemDetailsContext
                    {
                        HttpContext = contexto.HttpContext,
                        ProblemDetails = new ProblemDetails
                        {
                            Status = StatusCodes.Status429TooManyRequests,
                            Title = "Muitas tentativas de login",
                            Detail = "Aguarde 1 minuto e tente novamente."
                        }
                    });
            };
        });

        return services;
    }

    public static IServiceCollection AddSwaggerComJwt(this IServiceCollection services)
    {
        services.AddSwaggerGen(c =>
        {
            c.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "EsgAgua API",
                Version = "v1",
                Description = "Monitoramento de consumo de água, alertas de vazamento e desperdício e " +
                              "relatório de impacto hídrico por região (ESG 7). Faça login em /api/auth/login " +
                              "e cole o token no botão Authorize."
            });

            c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                In = ParameterLocation.Header,
                Description = "Cole só o token retornado pelo login (sem a palavra Bearer)."
            });
            c.AddSecurityRequirement(new OpenApiSecurityRequirement
            {
                {
                    new OpenApiSecurityScheme
                    {
                        Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
                    },
                    Array.Empty<string>()
                }
            });

            // Comentários /// dos controllers e ViewModels aparecem como descrição no Swagger.
            var xml = Path.Combine(AppContext.BaseDirectory, $"{Assembly.GetExecutingAssembly().GetName().Name}.xml");
            if (File.Exists(xml))
            {
                c.IncludeXmlComments(xml);
            }
        });

        return services;
    }
}
