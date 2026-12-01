using System.Globalization;
using System.Text.Json.Serialization;
using EsgAgua.Api.Data;
using EsgAgua.Api.Infraestrutura;
using EsgAgua.Api.Services.Alertas;
using EsgAgua.Api.Services.Clima;
using EsgAgua.Api.Services.Comum;
using EsgAgua.Api.Services.Leituras;
using EsgAgua.Api.Services.Relatorios;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

// Cultura fixa em pt-BR: mensagens e números iguais no Windows e no Docker (ex.: "1,8 L/min").
var culturaPadrao = new CultureInfo("pt-BR");
CultureInfo.DefaultThreadCurrentCulture = culturaPadrao;
CultureInfo.DefaultThreadCurrentUICulture = culturaPadrao;

var builder = WebApplication.CreateBuilder(args);

// Serviços (injeção de dependência).

// Segurança: JWT (login + [Authorize] com perfis), rate limit no login. Ver Infraestrutura/ConfiguracaoSeguranca.
builder.Services.AddSegurancaJwt(builder.Configuration);

// Tratamento global de exceções: IExceptionHandler + ProblemDetails padronizado (com traceId).
builder.Services.AddExceptionHandler<ExcecaoGlobalHandler>();
builder.Services.AddProblemDetails(options =>
    options.CustomizeProblemDetails = contexto =>
        contexto.ProblemDetails.Extensions.TryAdd("traceId", contexto.HttpContext.TraceIdentifier));

// Validação avançada: todos os validadores FluentValidation do projeto (ViewModels/Validadores).
builder.Services.AddValidatorsFromAssemblyContaining<Program>();

// Health check: GET /health responde Healthy se a API e o banco estão no ar.
builder.Services.AddHealthChecks().AddDbContextCheck<EsgAguaDbContext>("banco");

// Banco: SQL Server. A connection string "Default" vem do appsettings.Development.json (LocalDB)
// ou da variável de ambiente ConnectionStrings__Default (Docker).
builder.Services.AddDbContext<EsgAguaDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("Default"),
        // Tenta de novo em falhas passageiras de rede (comuns quando banco e API sobem juntos no Docker).
        sql => sql.EnableRetryOnFailure(maxRetryCount: 5, maxRetryDelay: TimeSpan.FromSeconds(10), errorNumbersToAdd: null)));

// Usuário logado (lido das claims do JWT a partir da Fase 6).
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IUsuarioAtual, UsuarioAtual>();

// Regras de negócio.
builder.Services.AddScoped<ILeituraService, LeituraService>();
builder.Services.AddScoped<IAlertaService, AlertaService>();
builder.Services.AddScoped<IRelatorioService, RelatorioService>();

// Integração externa: Open-Meteo com HttpClient tipado (IHttpClientFactory) e cache em memória.
builder.Services.Configure<OpenMeteoOptions>(builder.Configuration.GetSection(OpenMeteoOptions.Secao));
builder.Services.AddMemoryCache();
builder.Services.AddHttpClient<IClimaService, OpenMeteoClimaService>((sp, http) =>
{
    var options = sp.GetRequiredService<IOptions<OpenMeteoOptions>>().Value;
    http.BaseAddress = new Uri(options.BaseUrl);
    http.Timeout = TimeSpan.FromSeconds(options.TimeoutSegundos);
});

builder.Services.AddControllers(options =>
    {
        // Filtro global: valida com FluentValidation todo argumento que tiver um IValidator<T>.
        options.Filters.Add<ValidacaoFilter>();
        MensagensDeBinding.TraduzirParaPortugues(options.ModelBindingMessageProvider);
    })
    // Erros de binding (JSON malformado, tipo errado) com o mesmo título dos erros de validação.
    .ConfigureApiBehaviorOptions(options =>
        options.InvalidModelStateResponseFactory = MensagensDeBinding.CriarRespostaDeErro)
    // Enums aceitos e devolvidos como texto ("Vazamento") em vez de número.
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerComJwt();

var app = builder.Build();

// Primeiro do pipeline: captura exceções de tudo que vem depois.
app.UseExceptionHandler();
// 404/405 sem corpo (rota inexistente, verbo errado) também saem como ProblemDetails.
app.UseStatusCodePages();

// Aplica as migrations pendentes ao subir: o banco é criado e recebe o seed no primeiro start.
// No ambiente "Testing" (testes xUnit) o banco é outro (SQLite, Fase 7), então pula.
if (!app.Environment.IsEnvironment("Testing"))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<EsgAguaDbContext>();
    db.Database.Migrate();
}

// Swagger ligado em todos os ambientes para facilitar a avaliação (inclusive no Docker).
app.UseSwagger();
app.UseSwaggerUI();

app.UseHttpsRedirection();

// Ordem importa: primeiro descobre QUEM é (token), depois checa SE PODE (perfil), depois o limite de tentativas.
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapControllers();
app.MapHealthChecks("/health");

app.Run();

// Torna a classe Program visível para o projeto de testes (WebApplicationFactory<Program>).
public partial class Program { }
