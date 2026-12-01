namespace EsgAgua.Api.Models;

/// <summary>Perfil de acesso do usuário (vira a role do JWT na Fase 6).</summary>
public enum PerfilUsuario
{
    Admin,
    Morador
}

public enum TipoImovel
{
    Residencia,
    Empresa
}

public enum TipoAlerta
{
    Vazamento,
    Desperdicio
}

public enum SeveridadeAlerta
{
    Baixa,
    Media,
    Alta
}
