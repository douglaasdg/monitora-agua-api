using EsgAgua.Api.ViewModels.Comum;
using FluentValidation;

namespace EsgAgua.Api.ViewModels.Validadores;

/// <summary>Regras de paginação, reaproveitadas (Include) pelos filtros de cada listagem.</summary>
public class PaginacaoQueryValidator : AbstractValidator<PaginacaoQuery>
{
    public PaginacaoQueryValidator()
    {
        RuleFor(p => p.Page)
            .GreaterThanOrEqualTo(1)
            .WithMessage("page deve ser maior ou igual a 1.");

        RuleFor(p => p.PageSize)
            .InclusiveBetween(1, PaginacaoQuery.TamanhoMaximoPagina)
            .WithMessage($"pageSize deve estar entre 1 e {PaginacaoQuery.TamanhoMaximoPagina}.");
    }
}
