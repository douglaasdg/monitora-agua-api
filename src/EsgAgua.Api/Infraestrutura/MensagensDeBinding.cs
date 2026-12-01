using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;

namespace EsgAgua.Api.Infraestrutura;

/// <summary>
/// Erros que acontecem ANTES da validação (o ASP.NET Core não conseguiu converter a entrada,
/// ex.: "page=abc" ou "tipo=Incendio"). Traduz as mensagens e usa o mesmo formato do ValidacaoFilter.
/// </summary>
public static class MensagensDeBinding
{
    public const string TituloErroValidacao = "Um ou mais campos são inválidos.";

    public static void TraduzirParaPortugues(DefaultModelBindingMessageProvider mensagens)
    {
        mensagens.SetAttemptedValueIsInvalidAccessor((valor, campo) => $"O valor '{valor}' não é válido para {campo}.");
        mensagens.SetNonPropertyAttemptedValueIsInvalidAccessor(valor => $"O valor '{valor}' não é válido.");
        mensagens.SetValueIsInvalidAccessor(valor => $"O valor '{valor}' é inválido.");
        mensagens.SetValueMustNotBeNullAccessor(valor => $"O valor '{valor}' não pode ser nulo.");
        mensagens.SetMissingBindRequiredValueAccessor(campo => $"O campo {campo} é obrigatório.");
        mensagens.SetMissingKeyOrValueAccessor(() => "Valor obrigatório.");
        mensagens.SetMissingRequestBodyRequiredValueAccessor(() => "O corpo da requisição é obrigatório.");
        mensagens.SetValueMustBeANumberAccessor(campo => $"O campo {campo} deve ser um número.");
        mensagens.SetUnknownValueIsInvalidAccessor(campo => $"O valor informado não é válido para {campo}.");
        mensagens.SetNonPropertyUnknownValueIsInvalidAccessor(() => "O valor informado não é válido.");
        mensagens.SetNonPropertyValueMustBeANumberAccessor(() => "O valor deve ser um número.");
    }

    public static IActionResult CriarRespostaDeErro(ActionContext context)
    {
        var problemDetails = context.HttpContext.RequestServices
            .GetRequiredService<ProblemDetailsFactory>()
            .CreateValidationProblemDetails(context.HttpContext, context.ModelState,
                statusCode: StatusCodes.Status400BadRequest,
                title: TituloErroValidacao);

        return new BadRequestObjectResult(problemDetails)
        {
            ContentTypes = { "application/problem+json" }
        };
    }
}
