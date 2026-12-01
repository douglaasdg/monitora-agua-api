using System.Net;
using System.Net.Http.Json;
using EsgAgua.Api.ViewModels.Autenticacao;

namespace EsgAgua.Tests.Controllers;

public class AuthControllerTests : IClassFixture<EsgAguaApiFactory>
{
    private readonly HttpClient _client;

    public AuthControllerTests(EsgAguaApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Post_Login_ReturnsHttpStatusCode200()
    {
        // Arrange
        var request = "/api/auth/login";

        // Act
        var response = await _client.PostAsJsonAsync(request, new { email = "admin@esgagua.com", senha = "Admin@123" });

        // Assert
        response.EnsureSuccessStatusCode(); // Esta linha verifica se o status code é 200
    }

    [Fact]
    public async Task Post_Login_DevolveTokenComOPerfilDoUsuario()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/login",
            new { email = "morador@esgagua.com", senha = "Morador@123" });

        var login = await response.Content.ReadFromJsonAsync<LoginRespostaViewModel>();
        Assert.NotNull(login);
        Assert.False(string.IsNullOrWhiteSpace(login.Token));
        Assert.Equal("Morador", login.Usuario.Perfil);
        Assert.True(login.ExpiraEm > DateTime.UtcNow);
    }

    [Theory]
    [InlineData("admin@esgagua.com", "senha-errada")]
    [InlineData("ninguem@esgagua.com", "Admin@123")]
    public async Task Post_Login_ComCredenciaisInvalidas_Retorna401(string email, string senha)
    {
        var response = await _client.PostAsJsonAsync("/api/auth/login", new { email, senha });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
