# EsgAgua API — Monitoramento de Água (ESG 7)

API REST em **.NET 8** para o tema ESG 7 (*Acesso à água e preservação de recursos naturais*) da atividade avaliativa da FIAP.

Sensores de residências e empresas enviam leituras de consumo. A API **detecta vazamentos e desperdício automaticamente**. Ela também gera um **relatório de impacto hídrico por região**, que cruza o consumo com a **chuva real do período** (API pública Open-Meteo) e sugere um plano de mitigação.

> **Andamento:** todas as fases (0 a 8) estão concluídas: API, 35 testes, Docker, coleção do Postman e script dos ZIPs de entrega. O detalhe de cada fase está em [`CLAUDE.md`](CLAUDE.md).

---

## Como rodar com Docker (API + SQL Server)

Não precisa instalar .NET nem SQL Server: só o [Docker Desktop](https://www.docker.com/products/docker-desktop/).

1. Copie o arquivo de exemplo e, se quiser, troque a senha e a chave:

   ```powershell
   Copy-Item .env.example .env
   ```

2. Suba os dois containers. A primeira vez demora alguns minutos, porque baixa as imagens.

   ```powershell
   docker compose up --build
   ```

3. Abra o Swagger em **http://localhost:8080/swagger**.

O `docker-compose.yml` sobe o SQL Server 2022 primeiro e só inicia a API quando o banco já responde. Ao subir, a API cria o banco, aplica as migrations e grava os usuários de teste. Os dados ficam guardados num volume do Docker.

| Comando | Para quê |
|---|---|
| `docker compose up --build -d` | Sobe em segundo plano |
| `docker compose logs -f api` | Mostra os logs da API |
| `docker compose down` | Para os containers e mantém os dados |
| `docker compose down -v` | Para os containers e **apaga** o banco |

Para olhar as tabelas pelo SSMS ou pelo Azure Data Studio, conecte em `localhost,14333`, usuário `sa`, com a senha do `.env`.

---

## Como rodar sem Docker

**Pré-requisitos:**
- .NET SDK 8 ou mais novo
- SQL Server LocalDB, que já vem com o Visual Studio. Para conferir, rode `sqllocaldb info`.

**Passos:**

1. Suba a API. Ela cria o banco sozinha e aplica as migrations e os dados iniciais.

   ```powershell
   dotnet run --project src/EsgAgua.Api --launch-profile http
   ```

2. Abra o Swagger em **http://localhost:5266/swagger**.

Pelo Visual Studio: abra `EsgAgua.sln`, defina **EsgAgua.Api** como projeto de inicialização e aperte **F5**.

**Testar no Swagger:**

1. Em `POST /api/auth/login`, envie `{ "email": "admin@esgagua.com", "senha": "Admin@123" }`.
2. Copie o `token` da resposta.
3. Clique em **Authorize** e cole só o token, sem escrever "Bearer".

**Usuários de teste** (criados pelo seed):

| E-mail | Senha | Perfil | Imóveis |
|---|---|---|---|
| `admin@esgagua.com` | `Admin@123` | Admin | Vê tudo |
| `morador@esgagua.com` | `Morador@123` | Morador | 1 e 2 (São Paulo - Zona Sul) |
| `empresa@esgagua.com` | `Morador@123` | Morador | 3 (Campinas) |

**Outros comandos:**

```powershell
dotnet test                                                # roda os 35 testes (sem banco real e sem internet)
dotnet tool restore                                        # instala o dotnet-ef na versão do projeto
dotnet ef database drop --project src/EsgAgua.Api --force  # zera o banco; o seed volta no próximo start
```

O health check fica em `http://localhost:5266/health`.

---

## Coleção do Postman

A pasta [`postman/`](postman) tem a coleção e dois ambientes:

| Arquivo | Para quê |
|---|---|
| `EsgAgua-API.postman_collection.json` | 22 requisições em 5 pastas, cada uma com testes automáticos |
| `EsgAgua-Docker.postman_environment.json` | `baseUrl` = `http://localhost:8080` |
| `EsgAgua-Local.postman_environment.json` | `baseUrl` = `http://localhost:5266` |

**Para usar:**

1. No Postman, clique em **Import** e arraste os 3 arquivos.
2. Escolha o ambiente (Docker ou Local) no canto superior direito.
3. Rode **1. Autenticação → Login Admin**. O token fica salvo e as outras requisições já o usam.
4. Para rodar tudo de uma vez, clique na coleção, depois em **Run**, e rode na ordem.

O que a coleção cobre:
- login e as falhas de login;
- leitura normal;
- 3 leituras de madrugada que geram um **vazamento**;
- 700 L num imóvel de 600 L/dia, que geram um **desperdício**;
- resolver o alerta (200) e resolver de novo (409);
- o relatório da região;
- os erros 400, 401, 403 e 404.

As datas das leituras são sorteadas no passado, então dá para rodar a coleção várias vezes sem gerar leitura duplicada.

---

## Entrega (ZIPs)

O script abaixo gera os dois arquivos da entrega na pasta `entrega/`, que fica fora do Git:

```powershell
powershell -ExecutionPolicy Bypass -File scripts/gerar-zips.ps1
```

| Arquivo | Conteúdo |
|---|---|
| `EsgAgua-codigo-fonte.zip` | O código do último commit, com `Dockerfile`, `docker-compose.yml` e `Migrations/` |
| `EsgAgua-postman.zip` | A coleção e os 2 ambientes |

O ZIP do código sai com `git archive`, ou seja, só com o que está commitado. Por isso nunca leva `bin/`, `obj/`, `.vs/` nem o `.env`. O script também confere o conteúdo e avisa se faltar algo obrigatório.

---

## Endpoints

| Verbo e rota | O que faz | Acesso |
|---|---|---|
| `POST /api/auth/login` | Troca e-mail e senha por um JWT de 60 min. Limite de 5 tentativas por minuto | Público |
| `POST /api/leituras` | Registra a leitura do sensor e **gera alertas** de vazamento ou desperdício | Login |
| `GET /api/leituras?imovelId&inicio&fim&page&pageSize` | Lista leituras com paginação | Login |
| `GET /api/leituras/{id}` | Busca uma leitura | Login |
| `GET /api/alertas?resolvido&imovelId&tipo&page&pageSize` | Lista alertas com paginação | Login |
| `PATCH /api/alertas/{id}/resolver` | Marca o alerta como resolvido | Admin |
| `GET /api/relatorios/regioes/{regiaoId}?inicio&fim` | Relatório de impacto hídrico: consumo, limites, chuva, risco e plano de mitigação | Admin |

O **Morador** só vê e registra dados dos próprios imóveis. O **Admin** vê tudo.

### Regras de negócio

- **Vazamento:** gerado quando 3 leituras seguidas da mesma madrugada (0h às 5h, horário de Brasília) têm vazão maior que zero. A severidade depende da menor vazão: ≥ 5 L/min é Alta, ≥ 1 L/min é Média, o resto é Baixa. Sai no máximo 1 alerta por madrugada.
- **Desperdício:** gerado quando o consumo do dia passa do `LimiteDiarioLitros` do imóvel. A severidade depende de quanto passou: ≥ 150% é Alta, ≥ 120% é Média, o resto é Baixa. Sai no máximo 1 alerta por dia.
- **Risco hídrico do relatório:**

  | Consumo da região | Chuva do período | Risco |
  |---|---|---|
  | Acima do limite | Seca (< 2 mm/dia) | Alto |
  | Acima do limite | Normal ou sem dados | Moderado |
  | Dentro do limite | Seca (< 2 mm/dia) | Moderado |
  | Dentro do limite | Normal ou sem dados | Baixo |

- **Plano de mitigação:** montado por regras:
  - há vazamentos pendentes → inspecionar o encanamento;
  - há imóveis acima do limite → instalar redutores de vazão;
  - o período foi seco → reforçar o reuso de água;
  - o período foi chuvoso → captar água da chuva em cisternas.

---

## Arquitetura (MVVM)

```mermaid
flowchart LR
    Cliente["Cliente<br/>(Swagger / Postman / sensor)"] --> Filtros["Filtros globais<br/>JWT · validação · exceções"]
    Filtros --> Controllers["Controllers<br/>(finos)"]
    Controllers -- ViewModels --> Services["Services<br/>(regras de negócio)"]
    Services --> Data["Data<br/>EF Core DbContext"]
    Data --> SQL[("SQL Server")]
    Services --> Clima["IClimaService<br/>HttpClient + cache"]
    Clima --> OpenMeteo["Open-Meteo<br/>(chuva histórica)"]
```

| Pasta (`src/EsgAgua.Api`) | Papel |
|---|---|
| `Models/` | Entidades do banco: `Usuario`, `Regiao`, `Imovel`, `Leitura`, `Alerta` |
| `ViewModels/` | O que entra e sai da API (as entidades nunca são expostas) + `Validadores/` (FluentValidation) |
| `Services/` | Regras de negócio: leituras e alertas, relatório, autenticação, integração com a Open-Meteo |
| `Data/` | `EsgAguaDbContext`, mapeamento Fluent API (uma classe por entidade) e seed |
| `Migrations/` | Histórico do esquema do banco (EF Core) |
| `Controllers/` | Recebem a requisição, chamam o Service e devolvem o status HTTP. Não têm regra de negócio |
| `Infraestrutura/` | Peças transversais: filtro de validação, tratamento global de exceções, configuração de JWT e Swagger |

### Recursos técnicos

- **Paginação no banco:** `Skip`/`Take` viram `OFFSET … FETCH` no SQL, com `COUNT` separado. Também usamos `AsNoTracking`, projeções direto para o ViewModel e índices em `Leituras(ImovelId, DataHora)` (único) e `Alertas(Resolvido, DataHora)`.
- **Validação avançada:** FluentValidation aplicada por um filtro global. As regras são reaproveitadas, condicionais e entre campos (ex.: fim ≥ início e período de até 366 dias). Os erros saem como 400 `ValidationProblemDetails`, em português.
- **Exceções:** um `IExceptionHandler` transforma erros em ProblemDetails com `traceId`:
  - leitura duplicada → 409;
  - erro inesperado → 500, sem expor detalhes internos.
- **Segurança:**
  - JWT (HS256) com perfis via `[Authorize(Roles = "Admin")]`;
  - senha guardada só como hash (`PasswordHasher` do ASP.NET Core Identity);
  - a mesma resposta para e-mail inexistente e senha errada;
  - limite de tentativas no login (rate limiting);
  - a chave JWT fica fora do código em produção.
- **Integração externa:** Open-Meteo via `HttpClient` tipado (`IHttpClientFactory`), com timeout de 5 s, cache em memória (`IMemoryCache`, 6 h) e fallback. Se a API externa cair, o relatório sai sem a chuva e com um aviso.
- **Configurações iniciais:**
  - Swagger com botão Authorize e descrições vindas dos comentários `///`;
  - `appsettings` por ambiente;
  - health check em `/health`;
  - cultura pt-BR;
  - migrations aplicadas automaticamente ao subir.

### Relação com a figura "ASP.NET Core Architecture" do enunciado

| Bloco da figura | No projeto |
|---|---|
| Model Validation Filter | `Infraestrutura/ValidacaoFilter` + FluentValidation |
| InMemory Data Cache | `IMemoryCache` nos dados de chuva |
| EF Core DbContext → SQL Database | `EsgAguaDbContext` → SQL Server |
| ASP.NET Core Identity / Identity Providers | JWT com usuários no banco e `PasswordHasher` |
| Other Web API Clients / Third Party Services | `HttpClient` tipado para a Open-Meteo |
| Redis, Service Bus, Email/SMS | Fora do escopo; ficam como evolução futura |

---

## Testes

`tests/EsgAgua.Tests` tem **35 testes xUnit** que sobem a API inteira em memória com `WebApplicationFactory`. Eles não dependem do banco real nem da internet:

- o SQL Server é trocado por **SQLite em memória**, com o mesmo seed;
- a Open-Meteo é trocada por uma **versão falsa**;
- os **tokens JWT são reais**, gerados pelo mesmo serviço da API.

Cada controller tem o teste de status 200 no modelo pedido pelo professor:

| Controller | Teste |
|---|---|
| Auth | `Post_Login_ReturnsHttpStatusCode200` |
| Leituras | `Get_ReturnsHttpStatusCode200` |
| Alertas | `Get_ReturnsHttpStatusCode200` e `Patch_Resolver_ReturnsHttpStatusCode200_EDepois409` |
| Relatórios | `Get_ReturnsHttpStatusCode200` |

Além desses, há testes de:
- **regras:** vazamento, desperdício e relatório;
- **segurança:** 401, 403 e token falsificado;
- **validação e erros:** 400 e 500;
- **integração Open-Meteo:** leitura da resposta, cache e falhas.

---

## Estrutura do repositório

```
EsgAgua.sln
src/EsgAgua.Api/      → a API
tests/EsgAgua.Tests/  → testes xUnit
postman/              → coleção e ambientes do Postman
scripts/              → gerar-zips.ps1 (ZIPs da entrega)
Dockerfile            → imagem da API (build multi-stage)
docker-compose.yml    → API + SQL Server
.env.example          → modelo das variáveis do Docker (copiar para .env)
CLAUDE.md             → plano, decisões e andamento de cada fase
dotnet-tools.json     → versão do dotnet-ef usada no projeto
```

> **Atenção:** a chave JWT em `appsettings.Development.json` e as senhas do seed são **apenas para desenvolvimento**. No Docker e em produção, a chave e a senha do banco vêm do `.env`, que nunca vai para o Git nem para o ZIP.
