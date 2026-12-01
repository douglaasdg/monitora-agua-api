# Imagem da EsgAgua API (multi-stage).
# Etapa 1 compila com o SDK completo; etapa 2 roda só com o runtime do ASP.NET (imagem bem menor e sem compilador).
#
#   docker build -t esgagua-api .
#   docker compose up --build      (API + SQL Server; ver docker-compose.yml)

# ---------- Etapa 1: build ----------
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Primeiro só o .csproj: o restore fica em cache e só roda de novo quando os pacotes mudam.
COPY src/EsgAgua.Api/EsgAgua.Api.csproj src/EsgAgua.Api/
RUN dotnet restore src/EsgAgua.Api/EsgAgua.Api.csproj

COPY src/EsgAgua.Api/ src/EsgAgua.Api/
RUN dotnet publish src/EsgAgua.Api/EsgAgua.Api.csproj \
    --configuration Release \
    --no-restore \
    --output /app/publish \
    /p:UseAppHost=false

# ---------- Etapa 2: runtime ----------
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

# A API escuta na porta 8080 dentro do container (padrão das imagens do .NET 8).
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

COPY --from=build /app/publish .

# Roda sem privilégio de root (usuário "app" já existe na imagem oficial).
USER $APP_UID

# Ao subir, a API aplica as migrations no banco (Program.cs → Database.Migrate()).
# Variáveis obrigatórias: ConnectionStrings__Default e Jwt__Chave.
ENTRYPOINT ["dotnet", "EsgAgua.Api.dll"]
