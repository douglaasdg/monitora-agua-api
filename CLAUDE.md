# API ESG — Monitoramento de Água (.NET Core 8)

Atividade avaliativa em grupo da FIAP (Análise e Desenvolvimento de Sistemas).
Plano completo (Claude Doc): https://claude.ai/artifact/AAk4ZjKiooTv2XXh8Fpinf
Repositório do grupo (GitHub, branch `main`): https://github.com/douglaasdg/monitora-agua-api
Visão geral para o grupo: `README.md` (manter atualizado junto com este arquivo).

## Como trabalhar comigo

- **Neste projeto você pode escrever código** diretamente nos arquivos.
- Explique brevemente o que fez e por quê, para eu entender e conseguir apresentar o projeto.
- Rode build e testes (`dotnet build`, `dotnet test`) para validar o que foi feito.

## Tema

**Tema ESG 7 — Acesso à água e preservação de recursos naturais:**
- Monitoramento inteligente do consumo de água em residências e empresas.
- Sensores para detecção de vazamentos e alertas automáticos de desperdício.
- Relatórios sobre o impacto na disponibilidade hídrica da região e planos de mitigação.

## Requisitos obrigatórios da atividade

| Requisito | Como comprovar |
|---|---|
| Pelo menos 4 endpoints RESTful de negócio (CRUD de usuário não conta) | Controllers com regra real: alertas, relatórios, cálculos |
| Arquitetura MVVM | Camadas separadas: Models, ViewModels, Services, Data, Controllers |
| Paginação nos endpoints de listagem | `page` + `pageSize`, resposta com `totalItems`, `totalPages` |
| Autenticação e autorização nos endpoints críticos | JWT + `[Authorize]` com roles |
| Validação avançada | DataAnnotations ou FluentValidation nos ViewModels |
| Tratamento global de exceções | `IExceptionHandler` + ProblemDetails |
| Banco de dados + migrations (EF Core) | Oracle da FIAP ou SQL Server local; pasta `Migrations` no ZIP |
| Consultas otimizadas | Paginação no banco (`Skip`/`Take`), `AsNoTracking`, projeções |
| "Funcionalidades avançadas e **integrações complexas**", "potencial de uso em produção" | Pelo menos uma integração externa (ver decisão pendente abaixo) |
| "Configurações iniciais" | Swagger com JWT, appsettings por ambiente, health check, logging |
| 1 teste xUnit por controller validando status 200 (**todos** os controllers, inclusive Auth) | Projeto de testes separado (`WebApplicationFactory`) |
| Dockerfile | Na raiz do projeto |
| Coleção Postman/Insomnia | Entregue em ZIP separado |

Exemplo de teste exigido pelo professor:

```csharp
[Fact]
public async Task Get_ReturnsHttpStatusCode200()
{
    var request = "/Products";
    var response = await _client.GetAsync(request);
    response.EnsureSuccessStatusCode();
}
```

**Armadilhas nos testes:** não depender do banco real (trocar por InMemory/SQLite na fábrica de testes) e tratar endpoints com `[Authorize]` (gerar token ou usar handler de autenticação fake), senão retornam 401.

## Entrega

1. ZIP com o código-fonte (com `Dockerfile` e `Migrations/`, sem `bin/` e `obj/`).
2. ZIP com a coleção do Postman/Insomnia.

## Fases do plano

0. Tema e escopo: entidades, endpoints, banco
1. Estrutura da solution (API + projeto xUnit) e pastas MVVM
2. Banco e migrations (EF Core)
3. Endpoints de negócio (Services + Controllers finos)
4. Paginação e otimização
5. Validação e tratamento de exceções
6. Segurança (JWT, roles)
7. Testes xUnit
8. Docker, Postman, README e montagem dos ZIPs

## Status atual

- **Fases 0 a 8 concluídas.** Antes de entregar: rodar `scripts/gerar-zips.ps1` a partir do último commit e conferir os 2 ZIPs em `entrega/`.
- Fase 8: `Dockerfile` multi-stage (sdk:8.0 → aspnet:8.0, porta 8080, usuário não-root), `.dockerignore`, `docker-compose.yml` (SQL Server 2022 com healthcheck via sqlcmd → API só sobe com o banco pronto; porta do SQL no host 14333; volume `sqlserver-dados`), `.env.example` (`SQL_SA_SENHA`, `JWT_CHAVE`; `.env` real fica fora do Git). `UseSqlServer` com `EnableRetryOnFailure`. Coleção Postman em `postman/` (22 requisições com testes, token salvo em variável, datas sorteadas no passado; ambientes Docker 8080 e Local 5266). `scripts/gerar-zips.ps1` (git archive do HEAD + Compress-Archive de `postman/`, confere Dockerfile/compose/Migrations e ausência de bin/obj/.vs/.env). README com Docker, Postman e entrega.
- Fase 7: 35 testes passando (rodados 3 vezes seguidas, estáveis), sem banco real e sem internet. Teste no modelo do professor (`*_ReturnsHttpStatusCode200` com `EnsureSuccessStatusCode`) em todos os controllers: Auth, Leituras, Alertas (GET e PATCH), Relatorios.
- Fase 6: 14 testes passando (5 novos de segurança). Conferido contra o LocalDB: login dos 3 usuários do seed, 401 com senha errada e e-mail inexistente (mesma mensagem), 401 sem token (ProblemDetails + `WWW-Authenticate: Bearer`), Morador vê só os próprios dados (empresa: 0 leituras; 404 ao gravar em imóvel alheio), 403 do Morador no relatório e no resolver, 429 na 6ª tentativa de login no minuto, API não sobe sem `Jwt:Chave`.
- Fase 4: SQL conferido nos logs do EF: `COUNT(*)` + `OFFSET/FETCH` no banco, só as colunas do ViewModel, JOIN com Imoveis depois de paginar.
- Fase 5: 7 testes passando (fumaça, 4 de validação, 2 do handler). Chamadas reais conferidas: 409 em leitura duplicada, 400 traduzido em binding/validação, 405/404 em ProblemDetails, `/health` Healthy, migration nova aplicada no start.
- Fase 2: migration `CriacaoInicial` aplicada no LocalDB (banco `EsgAgua`), `has-pending-model-changes` limpo, API sobe e responde 200.
- Fase 3: endpoints testados de verdade contra o LocalDB (alerta de vazamento e de desperdício gerados, paginação, 404/409/400, relatório com chuva real, cache e fallback com a Open-Meteo fora do ar). A paginação (`ToPaginaAsync`, Skip/Take no banco), `AsNoTracking` e projeções já entraram aqui. O LocalDB de dev ficou com 5 leituras e 2 alertas de teste (zerar com `dotnet ef database drop --project src/EsgAgua.Api` e subir a API de novo).

### Estrutura

- `EsgAgua.sln` → `src/EsgAgua.Api` (Web API net8.0, controllers + Swagger) e `tests/EsgAgua.Tests` (xUnit + `Microsoft.AspNetCore.Mvc.Testing` 8.0.34).
- Pastas MVVM na API: `Models`, `ViewModels`, `Services`, `Data`, `Controllers`.
- `Program.cs` termina com `public partial class Program { }` para o `WebApplicationFactory<Program>`.
- `tests/EsgAgua.Tests/EsgAguaApiFactory.cs`: fábrica de testes, ambiente `Testing` (aqui entram SQLite, auth fake e fake da Open-Meteo na Fase 7).
- `Data/EsgAguaDbContext.cs` + `Data/Configurations/*Configuration.cs` (Fluent API, uma classe por entidade) + `Data/Seed/DadosIniciais.cs` (HasData) + `Migrations/`.
- `Program.cs` aplica `Database.Migrate()` ao subir, exceto no ambiente `Testing`. Swagger ligado em todos os ambientes.
- `dotnet-ef` 8.0.11 como ferramenta local (`dotnet-tools.json`): `dotnet tool restore`, depois `dotnet ef migrations add <Nome> --project src/EsgAgua.Api --output-dir Migrations`.
- Pacotes da API: EF Core SqlServer/Design 8.0.11, `Microsoft.Extensions.Identity.Core` 8.0.11 (`PasswordHasher` para as senhas).
- Usuários de teste do seed (senhas em `DadosIniciais.cs`): `admin@esgagua.com` (Admin), `morador@esgagua.com` (imóveis 1 e 2), `empresa@esgagua.com` (imóvel 3). Hashes fixos: não regenerar, senão cada migration nova regrava os usuários.
- Enums salvos como texto (`HasConversion<string>()`). Alerta→Leitura com `Restrict` (SQL Server não aceita dois caminhos de cascata).
- Camadas da Fase 3:
  - `ViewModels/{Comum,Leituras,Alertas,Relatorios}`: entrada/saída da API. `PaginacaoQuery` (page, pageSize ≤ 100) e `PaginaViewModel<T>` (items, page, pageSize, totalItems, totalPages).
  - `Services/Comum`: `PaginacaoExtensions.ToPaginaAsync`, `FusoHorario` (Brasília = UTC-3 fixo; banco em UTC), `IUsuarioAtual` (lê claims; null = Admin/sem login, id = Morador → filtro dos próprios imóveis; já pronto para a Fase 6).
  - `Services/Leituras/LeituraService`: regras de vazamento e desperdício (1 alerta por madrugada / por dia), leitura + alertas num único `SaveChanges`.
  - `Services/Alertas/AlertaService`, `Services/Relatorios/RelatorioService` (GROUP BY no banco, risco Baixo/Moderado/Alto, plano de mitigação por regras).
  - `Services/Clima`: `IClimaService` + `OpenMeteoClimaService` (`AddHttpClient`, seção `OpenMeteo` no appsettings, `IMemoryCache` 6 h, fallback → null).
  - Controllers finos: `LeiturasController` (POST 201, GET paginado, GET `{id}`), `AlertasController` (GET paginado, PATCH resolver 200/404/409), `RelatoriosController`. Erros devolvidos com `Problem(...)` (ProblemDetails).
  - JSON com `JsonStringEnumConverter` (enums como texto).
- Camadas da Fase 5:
  - `ViewModels/Validadores/*`: FluentValidation 11.11 (`AddValidatorsFromAssemblyContaining<Program>`). `PaginacaoQueryValidator` reaproveitado via `Include`; regras condicionais (`When`) e entre campos (fim ≥ inicio, período ≤ 366 dias, data não futura). Sem DataAnnotations nos ViewModels.
  - `Infraestrutura/ValidacaoFilter`: filtro global (o "Model Validation Filter" da figura) que acha o `IValidator<T>` de cada argumento e devolve 400 ValidationProblemDetails. Usa um `ModelStateDictionary` próprio para manter as chaves em camelCase.
  - `Infraestrutura/MensagensDeBinding`: mensagens de binding em pt-BR e o mesmo título nos 400 de binding.
  - `Infraestrutura/ExcecaoGlobalHandler` (`IExceptionHandler`): violação de índice único (SQL 2601/2627) → 409, concorrência → 409, timeout → 504, resto → 500 sem vazar a mensagem (só em Development). `AddProblemDetails` com `traceId`, `UseExceptionHandler` + `UseStatusCodePages`.
  - Índice `Leituras(ImovelId, DataHora)` agora ÚNICO (migration `LeituraUnicaPorHorario`): reenvio duplicado do sensor → 409.
  - Cultura fixa pt-BR no `Program.cs`; health check `/health` com `AddDbContextCheck`.
  - Controllers sem `[Produces("application/json")]`: ele sobrescrevia o `application/problem+json` dos erros.
- Camadas da Fase 6:
  - `Infraestrutura/ConfiguracaoSeguranca`: `AddSegurancaJwt` (JwtOptions com `ValidateOnStart` exigindo chave ≥ 32 bytes; JwtBearer com `MapInboundClaims = false`, `NameClaimType = "name"`, `RoleClaimType = "role"`, ClockSkew 30 s; rate limit `login` por IP, `Seguranca:LoginTentativasPorMinuto` = 5, 429 em ProblemDetails) e `AddSwaggerComJwt` (botão Authorize + comentários XML).
  - `Services/Autenticacao`: `JwtOptions` (seção `Jwt`: Emissor, Audiencia, ExpiracaoMinutos 60, Chave), `TokenService` (JsonWebTokenHandler, HS256, claims `sub`/`name`/`email`/`role`/`jti`; `ClaimsToken` com os nomes), `AuthService` (PasswordHasher<Usuario>, mesma resposta e mesmo tempo para e-mail inexistente e senha errada).
  - Chave JWT: dev em `appsettings.Development.json` (só dev); Docker/produção via `Jwt__Chave`. Testes: `EsgAguaApiFactory.ChaveJwtDeTeste`.
  - `AuthController` (`POST /api/auth/login`, `[AllowAnonymous]`, `[EnableRateLimiting("login")]`). `[Authorize]` em Leituras e Alertas; `[Authorize(Roles = Perfis.Admin)]` no PATCH resolver e no RelatoriosController. `Models/Perfis` com as constantes.
  - `IUsuarioAtual` lê `sub`; nega por padrão (sem login → id -1; só Admin autenticado fica sem filtro).
  - Testes: `EsgAguaApiFactory.CriarCliente(perfil, usuarioId)` / `Autenticar(...)` geram token real pelo `TokenService`. Login com banco fica para a Fase 7 (SQLite).
  - Pipeline: `UseAuthentication` → `UseAuthorization` → `UseRateLimiter`.
- Testes (Fase 7), em `tests/EsgAgua.Tests`:
  - `EsgAguaApiFactory`: SQLite `:memory:` com conexão aberta durante a vida da fábrica + `EnsureCreated` (seed do HasData) em `CreateHost`; `IClimaService` → `Fakes/ClimaServiceFake` (30 mm, 1,5 mm/dia = período seco); `Seguranca:LoginTentativasPorMinuto` = 1000. Cada classe (`IClassFixture`) tem banco próprio.
  - `Controllers/{Auth,Leituras,Alertas,Relatorios}ControllerTests`: teste 200 do professor + cenários (vazamento de madrugada, desperdício → resolver 200 → 409, Morador sem acesso ao imóvel 3, relatório cruzando consumo × chuva fake → risco Moderado).
  - `Integracoes/OpenMeteoClimaServiceTests`: unitários com `HttpMessageHandler` falso (parse, null ignorado, cache, 500/JSON inválido/sem dados/fora do ar → null, período futuro não chama a API).
  - Também: `ApiStartupTests`, `ValidacaoTests`, `ExcecaoGlobalHandlerTests`, `SegurancaTests`.
  - Datas nos testes calculadas a partir de "hoje" (o validador recusa futuro e > 365 dias); dia do relatório calculado em horário de Brasília.
  - O rate limit do login agora lê `Seguranca:LoginTentativasPorMinuto` na hora da requisição (antes lia no registro e o teste não conseguia trocar).
  - Violação de índice único no SQLite vira 500 nos testes (o handler só reconhece o código do SQL Server); não há teste de 409 de duplicada no SQLite.

### Decisões da Fase 0

- [x] Tema escolhido: 7 (Água)
- [x] Banco: **SQL Server local** (mudou de Oracle em 30/11/2026). `Microsoft.EntityFrameworkCore.SqlServer` 8.x. Testes usam SQLite na fábrica de testes.
- [x] Entidades:
  - `Usuario`: Id, Nome, Email, SenhaHash, Perfil (Admin | Morador)
  - `Regiao`: Id, Nome, Latitude, Longitude (coordenadas usadas na integração de chuva)
  - `Imovel`: Id, Nome, Tipo (Residencia | Empresa), RegiaoId, LimiteDiarioLitros, UsuarioId
  - `Leitura`: Id, ImovelId, DataHora, VolumeLitros, VazaoLitrosMin
  - `Alerta`: Id, ImovelId, LeituraId, Tipo (Vazamento | Desperdicio), Severidade (Baixa | Media | Alta), Mensagem, DataHora, Resolvido, ResolvidoEm
  - Usuários, regiões e imóveis entram por seed na migration (sem CRUD).
  - Índices: `Leitura(ImovelId, DataHora)` e `Alerta(Resolvido, DataHora)`.
- [x] Endpoints:
  - `POST /api/auth/login` (público, gera JWT; não conta como negócio)
  - `POST /api/leituras` (login): registra leitura e gera alerta. **Vazamento:** entre 0h e 5h, as 3 últimas leituras do imóvel com vazão > 0. **Desperdício:** soma do dia passa do `LimiteDiarioLitros`.
  - `GET /api/leituras?imovelId&page&pageSize` (login, paginado)
  - `GET /api/alertas?resolvido&page&pageSize` (login, paginado)
  - `PATCH /api/alertas/{id}/resolver` (Admin)
  - `GET /api/relatorios/regioes/{regiaoId}?inicio&fim` (Admin): consumo agregado x limites x chuva do período (Open-Meteo) + plano de mitigação
  - Morador só vê dados dos próprios imóveis; Admin vê tudo.

### Integração externa (decidida)

O enunciado pede "integrações complexas". No relatório por região, a API consulta a **Open-Meteo Historical Weather API** (`archive-api.open-meteo.com/v1/archive`, `daily=precipitation_sum`, gratuita, sem chave) pela latitude/longitude da `Regiao`.
- `HttpClient` tipado (`IClimaService`) registrado com `AddHttpClient`, timeout curto e fallback: se a API falhar, o relatório sai sem os dados de chuva e com um aviso.
- Resultado em cache com `IMemoryCache` (mesma região e período não consultam de novo).
- O plano de mitigação cruza consumo x limite x chuva.
- O arquivo de dados tem ~5 dias de atraso: períodos que terminam nos últimos dias vêm incompletos.
- Nos testes, `IClimaService` é substituído por um fake (sem chamada externa).

### Figura "ASP.NET Core Architecture" do enunciado → onde aparece no projeto

| Bloco da figura | No projeto |
|---|---|
| Kestrel atrás de proxy | API no container Docker (Kestrel) |
| Model Validation Filter | `[ApiController]` + FluentValidation nos ViewModels (Fase 5) |
| InMemory Data Cache | `IMemoryCache` nos dados de chuva (Fase 3) |
| EF Core DbContext → SQL Database | `EsgAguaDbContext` → SQL Server (Fase 2) |
| ASP.NET Core Identity / Identity Providers | JWT com usuários no banco via EF Core, senha com hash (Fase 6) |
| Other Web API Clients / Third Party Services | `HttpClient` tipado para a Open-Meteo (Fase 3) |
| Redis, Service Bus, Email/SMS | Fora do escopo (citar no README como evolução) |

### Cuidados com o banco

- **Dev:** SQL Server LocalDB (instalado: SQL Server 2025, instância `MSSQLLocalDB`). Connection string `Server=(localdb)\MSSQLLocalDB;Database=EsgAgua;Trusted_Connection=True;TrustServerCertificate=True` no `appsettings.Development.json` (sem senha, autenticação do Windows).
- **Docker:** LocalDB não é acessível de dentro do container. Usar `docker-compose.yml` com a API + container `mcr.microsoft.com/mssql/server:2022-latest`; senha do `sa` via variável de ambiente, connection string via `ConnectionStrings__Default`.
- A API aplica as migrations ao subir (`Database.Migrate()`), assim o banco é criado e inicializado (com o seed) no primeiro start, como o enunciado pede.
- Fluent API neutra de provider (sem `HasColumnType` específico), para o mesmo modelo funcionar no SQLite dos testes.
- Datas em `DateTime` UTC (evitar `DateTimeOffset`). Volumes em `double` (SQLite não agrega `decimal`).
- Ambiente: SDK 10/11 instalados com runtime 8.0 → projetos com `<TargetFramework>net8.0</TargetFramework>`.

Critérios para os endpoints não serem "CRUD simples": pelo menos um recebe dados e reage (regra que dispara alerta), pelo menos um calcula ou agrega (relatório por período) e a listagem paginada é de algo que cresce muito (leituras, alertas).

**Próxima tarefa:** revisão final do grupo e entrega. Manter README e CLAUDE.md atualizados a cada mudança; depois de qualquer alteração, commit, `git push` e gerar os ZIPs de novo.
