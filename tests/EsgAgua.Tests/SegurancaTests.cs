using System.Net;
using System.Net.Http.Headers;
using System.Text;
using EsgAgua.Api.Models;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace EsgAgua.Tests;

/// <summary>
/// Autenticação e autorização. Todos os casos são barrados antes do Service, sem banco.
/// </summary>
public class SegurancaTests : IClassFixture<EsgAguaApiFactory>
{
    private readonly EsgAguaApiFactory _factory;

    public SegurancaTests(EsgAguaApiFactory factory)
    {
        _factory = factory;
    }

    [Theory]
    [InlineData("/api/leituras")]
    [InlineData("/api/alertas")]
    [InlineData("/api/relatorios/regioes/1?inicio=2026-11-01&fim=2026-11-20")]
    public async Task EndpointDeNegocio_SemToken_Retorna401EmProblemDetails(string rota)
    {
        var response = await _factory.CreateClient().GetAsync(rota);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Relatorio_ComTokenDeMorador_Retorna403()
    {
        var client = _factory.CriarCliente(PerfilUsuario.Morador, usuarioId: 2);

        var response = await client.GetAsync("/api/relatorios/regioes/1?inicio=2026-11-01&fim=2026-11-20");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task ResolverAlerta_ComTokenDeMorador_Retorna403()
    {
        var client = _factory.CriarCliente(PerfilUsuario.Morador, usuarioId: 2);

        var response = await client.PatchAsync("/api/alertas/1/resolver", content: null);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task TokenAssinadoComOutraChave_Retorna401()
    {
        // Token com o mesmo conteúdo de um Admin, mas assinado com uma chave que a API não conhece.
        var tokenFalso = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = "EsgAgua.Api",
            Audience = "EsgAgua.Clientes",
            Expires = DateTime.UtcNow.AddHours(1),
            Claims = new Dictionary<string, object> { ["sub"] = "1", ["role"] = "Admin" },
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes("uma-chave-qualquer-que-nao-e-a-da-api-123456")),
                SecurityAlgorithms.HmacSha256)
        });

        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokenFalso);

        var response = await client.GetAsync("/api/leituras");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Swagger_DeclaraAutenticacaoBearer()
    {
        var swagger = await _factory.CreateClient().GetStringAsync("/swagger/v1/swagger.json");

        Assert.Contains("\"bearer\"", swagger);
        Assert.Contains("/api/auth/login", swagger);
    }
}
