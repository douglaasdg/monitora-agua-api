namespace EsgAgua.Tests;

/// <summary>
/// Teste de fumaça da Fase 1: garante que a API sobe e responde.
/// Os testes por controller (exigidos pelo professor) entram na Fase 7.
/// </summary>
public class ApiStartupTests : IClassFixture<EsgAguaApiFactory>
{
    private readonly HttpClient _client;

    public ApiStartupTests(EsgAguaApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Swagger_ReturnsHttpStatusCode200()
    {
        var request = "/swagger/v1/swagger.json";
        var response = await _client.GetAsync(request);
        response.EnsureSuccessStatusCode();
    }
}
