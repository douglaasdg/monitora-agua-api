namespace EsgAgua.Api.ViewModels.Comum;

/// <summary>Parâmetros de paginação recebidos na query string (?page=1&amp;pageSize=20).</summary>
public class PaginacaoQuery
{
    public const int TamanhoMaximoPagina = 100;

    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}
