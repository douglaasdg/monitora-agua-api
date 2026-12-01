namespace EsgAgua.Api.Models;

/// <summary>Nomes das roles usados no token e no [Authorize(Roles = ...)].</summary>
public static class Perfis
{
    public const string Admin = nameof(PerfilUsuario.Admin);
    public const string Morador = nameof(PerfilUsuario.Morador);
}
