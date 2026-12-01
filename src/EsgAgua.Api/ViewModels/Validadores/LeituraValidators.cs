using EsgAgua.Api.Services.Comum;
using EsgAgua.Api.ViewModels.Leituras;
using FluentValidation;

namespace EsgAgua.Api.ViewModels.Validadores;

/// <summary>Valida a leitura enviada pelo sensor antes de chegar nas regras de alerta.</summary>
public class RegistrarLeituraViewModelValidator : AbstractValidator<RegistrarLeituraViewModel>
{
    // Limites físicos plausíveis para um hidrômetro residencial/comercial.
    public const double VolumeMaximoLitros = 10_000;
    public const double VazaoMaximaLitrosMin = 500;
    public static readonly TimeSpan ToleranciaRelogioSensor = TimeSpan.FromMinutes(5);
    public const int IdadeMaximaDias = 365;

    public RegistrarLeituraViewModelValidator()
    {
        RuleFor(l => l.ImovelId)
            .GreaterThan(0)
            .WithMessage("imovelId é obrigatório e deve ser maior que zero.");

        RuleFor(l => l.VolumeLitros)
            .InclusiveBetween(0, VolumeMaximoLitros)
            .WithMessage($"volumeLitros deve estar entre 0 e {VolumeMaximoLitros:N0} litros.");

        RuleFor(l => l.VazaoLitrosMin)
            .InclusiveBetween(0, VazaoMaximaLitrosMin)
            .WithMessage($"vazaoLitrosMin deve estar entre 0 e {VazaoMaximaLitrosMin:N0} L/min.");

        // Regras condicionais: só valem quando a data foi enviada (sem data, a API usa a hora atual).
        When(l => l.DataHora.HasValue, () =>
        {
            RuleFor(l => l.DataHora)
                .Must(d => FusoHorario.NormalizarParaUtc(d!.Value) <= DateTime.UtcNow.Add(ToleranciaRelogioSensor))
                .WithMessage("dataHora não pode estar no futuro.")
                .Must(d => FusoHorario.NormalizarParaUtc(d!.Value) >= DateTime.UtcNow.AddDays(-IdadeMaximaDias))
                .WithMessage($"dataHora não pode ser anterior a {IdadeMaximaDias} dias.");
        });
    }
}

public class FiltroLeiturasQueryValidator : AbstractValidator<FiltroLeiturasQuery>
{
    public FiltroLeiturasQueryValidator()
    {
        Include(new PaginacaoQueryValidator());

        RuleFor(f => f.ImovelId)
            .GreaterThan(0)
            .When(f => f.ImovelId.HasValue)
            .WithMessage("imovelId deve ser maior que zero.");

        RuleFor(f => f.Fim)
            .GreaterThan(f => f.Inicio)
            .When(f => f.Inicio.HasValue && f.Fim.HasValue)
            .WithMessage("fim deve ser posterior a inicio.");
    }
}
