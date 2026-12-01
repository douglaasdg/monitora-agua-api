using EsgAgua.Api.ViewModels.Comum;
using Microsoft.EntityFrameworkCore;

namespace EsgAgua.Api.Services.Comum;

public static class PaginacaoExtensions
{
    /// <summary>
    /// Pagina NO BANCO: conta o total com COUNT e busca só a página pedida com
    /// OFFSET/FETCH (Skip/Take). Nunca carrega a tabela inteira na memória.
    /// A query recebida já deve estar ordenada e projetada para o ViewModel.
    /// </summary>
    public static async Task<PaginaViewModel<T>> ToPaginaAsync<T>(
        this IQueryable<T> query, PaginacaoQuery paginacao, CancellationToken ct)
    {
        var page = Math.Max(1, paginacao.Page);
        var pageSize = Math.Clamp(paginacao.PageSize, 1, PaginacaoQuery.TamanhoMaximoPagina);

        var totalItems = await query.CountAsync(ct);
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return new PaginaViewModel<T>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalItems = totalItems,
            TotalPages = (int)Math.Ceiling(totalItems / (double)pageSize)
        };
    }
}
