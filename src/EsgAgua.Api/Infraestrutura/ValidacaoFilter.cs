using System.Text.Json;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace EsgAgua.Api.Infraestrutura;

/// <summary>
/// "Model Validation Filter" da arquitetura do ASP.NET Core: roda antes de toda action.
/// Para cada argumento (corpo ou query) procura um IValidator&lt;T&gt; do FluentValidation;
/// se houver erros, responde 400 com ValidationProblemDetails e a action nem é executada.
/// Assim nenhum controller precisa chamar validação na mão.
/// </summary>
public class ValidacaoFilter : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var servicos = context.HttpContext.RequestServices;

        // Dicionário próprio (e não o ModelState da action): o ModelState ignora maiúsculas e
        // reaproveitaria as chaves criadas pelo model binding ("Fim" em vez de "fim").
        var erros = new ModelStateDictionary();

        foreach (var argumento in context.ActionArguments.Values)
        {
            if (argumento is null)
            {
                continue;
            }

            var tipoValidador = typeof(IValidator<>).MakeGenericType(argumento.GetType());
            if (servicos.GetService(tipoValidador) is not IValidator validador)
            {
                continue;
            }

            var resultado = await validador.ValidateAsync(
                new ValidationContext<object>(argumento), context.HttpContext.RequestAborted);

            foreach (var erro in resultado.Errors)
            {
                // "VolumeLitros" -> "volumeLitros", igual ao nome do campo no JSON.
                erros.AddModelError(JsonNamingPolicy.CamelCase.ConvertName(erro.PropertyName), erro.ErrorMessage);
            }
        }

        if (!erros.IsValid)
        {
            var problemDetails = servicos.GetRequiredService<ProblemDetailsFactory>()
                .CreateValidationProblemDetails(context.HttpContext, erros,
                    statusCode: StatusCodes.Status400BadRequest,
                    title: MensagensDeBinding.TituloErroValidacao);

            context.Result = new BadRequestObjectResult(problemDetails)
            {
                ContentTypes = { "application/problem+json" }
            };
            return;
        }

        await next();
    }
}
