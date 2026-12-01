using EsgAgua.Api.Models;

namespace EsgAgua.Api.Data.Seed;

/// <summary>
/// Dados iniciais gravados pela migration (HasData). Não há CRUD de usuários,
/// regiões ou imóveis: eles nascem aqui.
///
/// Credenciais de TESTE (só para desenvolvimento e para a coleção do Postman):
///   admin@esgagua.com    / Admin@123    (Admin)
///   morador@esgagua.com  / Morador@123  (Morador, dono dos imóveis 1 e 2)
///   empresa@esgagua.com  / Morador@123  (Morador, dono do imóvel 3)
///
/// Os hashes abaixo foram gerados com PasswordHasher (ASP.NET Core Identity).
/// Precisam ser fixos: se mudassem a cada build, toda migration nova tentaria regravar os usuários.
/// </summary>
public static class DadosIniciais
{
    private const string HashAdmin =
        "AQAAAAIAAYagAAAAELFLhdpjf8sqq37+Txn4VkrcwfGUcJMsHvigHdQ/TiT2hTUvvbd5pfygAmlGYxTpLg==";

    private const string HashMorador =
        "AQAAAAIAAYagAAAAEEJ9zC7qiXSyQHloWBbSeZjoalzu0/hXeWDIcJxQPcCaHWCOK6qfkrtjwvmHtD7shw==";

    public static readonly Usuario[] Usuarios =
    {
        new() { Id = 1, Nome = "Administrador", Email = "admin@esgagua.com", SenhaHash = HashAdmin, Perfil = PerfilUsuario.Admin },
        new() { Id = 2, Nome = "Ana Morador", Email = "morador@esgagua.com", SenhaHash = HashMorador, Perfil = PerfilUsuario.Morador },
        new() { Id = 3, Nome = "Empresa Exemplo", Email = "empresa@esgagua.com", SenhaHash = HashMorador, Perfil = PerfilUsuario.Morador }
    };

    public static readonly Regiao[] Regioes =
    {
        new() { Id = 1, Nome = "São Paulo - Zona Sul", Latitude = -23.6500, Longitude = -46.7000 },
        new() { Id = 2, Nome = "Campinas", Latitude = -22.9056, Longitude = -47.0608 }
    };

    public static readonly Imovel[] Imoveis =
    {
        new() { Id = 1, Nome = "Casa Jardim Marajoara", Tipo = TipoImovel.Residencia, LimiteDiarioLitros = 600, RegiaoId = 1, UsuarioId = 2 },
        new() { Id = 2, Nome = "Apartamento Santo Amaro", Tipo = TipoImovel.Residencia, LimiteDiarioLitros = 400, RegiaoId = 1, UsuarioId = 2 },
        new() { Id = 3, Nome = "Escritório Centro Campinas", Tipo = TipoImovel.Empresa, LimiteDiarioLitros = 2500, RegiaoId = 2, UsuarioId = 3 }
    };
}
