using EsgAgua.Api.ViewModels.Alertas;
using FluentValidation;

namespace EsgAgua.Api.ViewModels.Validadores;

public class FiltroAlertasQueryValidator : AbstractValidator<FiltroAlertasQuery>
{
    public FiltroAlertasQueryValidator()
    {
        Include(new PaginacaoQueryValidator());

        RuleFor(f => f.ImovelId)
            .GreaterThan(0)
            .When(f => f.ImovelId.HasValue)
            .WithMessage("imovelId deve ser maior que zero.");

        RuleFor(f => f.Tipo)
            .IsInEnum()
            .When(f => f.Tipo.HasValue)
            .WithMessage("tipo deve ser Vazamento ou Desperdicio.");
    }
}
