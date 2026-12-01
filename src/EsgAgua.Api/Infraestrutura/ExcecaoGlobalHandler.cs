using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace EsgAgua.Api.Infraestrutura;

/// <summary>
/// Tratamento global de exceções (.NET 8): qualquer exceção não tratada em qualquer endpoint
/// cai aqui e vira uma resposta padronizada em ProblemDetails (application/problem+json).
/// - Erros conhecidos viram o status certo (ex.: leitura duplicada → 409).
/// - Erros inesperados viram 500 sem expor stack trace nem mensagem interna fora do Development;
///   o traceId da resposta permite achar o erro completo no log.
/// </summary>
public class ExcecaoGlobalHandler : IExceptionHandler
{
    // Códigos do SQL Server para violação de índice único / chave primária.
    private static readonly int[] CodigosViolacaoUnicidade = { 2601, 2627 };

    private readonly IProblemDetailsService _problemDetailsService;
    private readonly IHostEnvironment _ambiente;
    private readonly ILogger<ExcecaoGlobalHandler> _logger;

    public ExcecaoGlobalHandler(
        IProblemDetailsService problemDetailsService,
        IHostEnvironment ambiente,
        ILogger<ExcecaoGlobalHandler> logger)
    {
        _problemDetailsService = problemDetailsService;
        _ambiente = ambiente;
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken ct)
    {
        var (status, titulo, detalhe) = Classificar(exception);

        if (status >= StatusCodes.Status500InternalServerError)
        {
            _logger.LogError(exception, "Erro não tratado em {Metodo} {Caminho}",
                httpContext.Request.Method, httpContext.Request.Path);
        }
        else
        {
            _logger.LogWarning(exception, "Requisição recusada com {Status}: {Titulo}", status, titulo);
        }

        httpContext.Response.StatusCode = status;

        return await _problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = new ProblemDetails
            {
                Status = status,
                Title = titulo,
                // Erro inesperado em Development mostra a mensagem real para facilitar o debug.
                Detail = status >= StatusCodes.Status500InternalServerError && _ambiente.IsDevelopment()
                    ? exception.Message
                    : detalhe
            }
        });
    }

    private static (int Status, string Titulo, string? Detalhe) Classificar(Exception exception) => exception switch
    {
        DbUpdateException { InnerException: SqlException sql } when CodigosViolacaoUnicidade.Contains(sql.Number) =>
            (StatusCodes.Status409Conflict, "Registro duplicado",
             "Já existe um registro com esses dados (ex.: leitura do mesmo imóvel no mesmo horário)."),

        DbUpdateConcurrencyException =>
            (StatusCodes.Status409Conflict, "Conflito de atualização",
             "O registro foi alterado por outra requisição. Tente novamente."),

        BadHttpRequestException bad =>
            (bad.StatusCode, "Requisição inválida", "A requisição não pôde ser lida."),

        TimeoutException =>
            (StatusCodes.Status504GatewayTimeout, "Tempo esgotado", "Uma dependência demorou demais para responder."),

        _ =>
            (StatusCodes.Status500InternalServerError, "Erro interno no servidor",
             "Ocorreu um erro inesperado. Informe o traceId ao suporte.")
    };
}
