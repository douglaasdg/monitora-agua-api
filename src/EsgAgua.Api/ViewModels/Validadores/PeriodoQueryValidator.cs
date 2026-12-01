using EsgAgua.Api.Services.Comum;
using EsgAgua.Api.ViewModels.Relatorios;
using FluentValidation;

namespace EsgAgua.Api.ViewModels.Validadores;

public class PeriodoQueryValidator : AbstractValidator<PeriodoQuery>
{
    public PeriodoQueryValidator()
    {
        RuleFor(p => p.Inicio)
            .NotNull().WithMessage("inicio é obrigatório (formato yyyy-MM-dd).")
            .LessThanOrEqualTo(_ => FusoHorario.HojeEmBrasilia())
            .WithMessage("inicio não pode estar no futuro.");

        RuleFor(p => p.Fim)
            .NotNull().WithMessage("fim é obrigatório (formato yyyy-MM-dd).");

        // Regras entre campos: só fazem sentido com as duas datas preenchidas.
        When(p => p.Inicio.HasValue && p.Fim.HasValue, () =>
        {
            RuleFor(p => p.Fim)
                .GreaterThanOrEqualTo(p => p.Inicio)
                .WithMessage("fim deve ser igual ou posterior a inicio.");

            RuleFor(p => p)
                .Must(p => p.Fim!.Value.DayNumber - p.Inicio!.Value.DayNumber + 1 <= PeriodoQuery.MaximoDias)
                .OverridePropertyName("fim")
                .WithMessage($"O período pode ter no máximo {PeriodoQuery.MaximoDias} dias.");
        });
    }
}
