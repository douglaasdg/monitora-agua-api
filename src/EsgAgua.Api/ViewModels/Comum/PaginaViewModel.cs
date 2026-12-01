namespace EsgAgua.Api.ViewModels.Comum;

/// <summary>Resposta padrão de toda listagem paginada.</summary>
public class PaginaViewModel<T>
{
    public IReadOnlyList<T> Items { get; init; } = Array.Empty<T>();
    public int Page { get; init; }
    public int PageSize { get; init; }
    public int TotalItems { get; init; }
    public int TotalPages { get; init; }
}
