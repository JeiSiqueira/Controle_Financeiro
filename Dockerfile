# syntax=docker/dockerfile:1

# =============================================================================
# Controle Financeiro API - Dockerfile multi-stage
#
# Targets:
#   final       -> imagem de runtime da API (padrão, usada em dev e produção)
#   migrations  -> executa as EF Core Migrations (efbundle) e encerra
# =============================================================================

ARG DOTNET_VERSION=10.0

# ---------- build ------------------------------------------------------------
FROM mcr.microsoft.com/dotnet/sdk:${DOTNET_VERSION} AS build
WORKDIR /src

# Copia apenas os .csproj primeiro para aproveitar o cache do restore
COPY Controle_Financeiro.API/Controle_Financeiro.API.csproj                       Controle_Financeiro.API/
COPY Controle_Financeiro.Application/Controle_Financeiro.Application.csproj       Controle_Financeiro.Application/
COPY Controle_Financeiro.Domain/Controle_Financeiro.Domain.csproj                 Controle_Financeiro.Domain/
COPY Controle_Financeiro.Infrastructure/Controle_Financeiro.Infrastructure.csproj Controle_Financeiro.Infrastructure/
COPY Controle_Financeiro.Shared/Controle_Financeiro.Shared.csproj                 Controle_Financeiro.Shared/
RUN dotnet restore Controle_Financeiro.API/Controle_Financeiro.API.csproj

COPY . .
RUN dotnet publish Controle_Financeiro.API/Controle_Financeiro.API.csproj \
      -c Release -o /app/publish --no-restore /p:UseAppHost=false

# ---------- migrations bundle -------------------------------------------------
FROM build AS migrations-build
ARG EF_TOOL_VERSION=10.0.0
RUN dotnet tool install --global dotnet-ef --version ${EF_TOOL_VERSION}
# Valores apenas para o design-time do EF (não conecta no banco durante o build)
ENV PATH="${PATH}:/root/.dotnet/tools" \
    Database__ServerVersion=8.4.0-mysql \
    ConnectionStrings__DefaultConnection="Server=localhost;Database=build;User=build;Password=build;"
RUN dotnet ef migrations bundle \
      --project Controle_Financeiro.Infrastructure/Controle_Financeiro.Infrastructure.csproj \
      --startup-project Controle_Financeiro.API/Controle_Financeiro.API.csproj \
      --configuration Release \
      --output /app/efbundle \
      --force

FROM mcr.microsoft.com/dotnet/aspnet:${DOTNET_VERSION} AS migrations
WORKDIR /app
COPY --from=migrations-build /app/efbundle ./efbundle
ENV Database__ServerVersion=8.4.0-mysql
USER $APP_UID
# A connection string é lida da variável ConnectionStrings__DefaultConnection
ENTRYPOINT ["./efbundle"]

# ---------- runtime -----------------------------------------------------------
FROM mcr.microsoft.com/dotnet/aspnet:${DOTNET_VERSION} AS final
WORKDIR /app
# LANG define a cultura (nomes de meses em português nos relatórios)
ENV ASPNETCORE_HTTP_PORTS=8080 \
    LANG=pt_BR.UTF-8
COPY --from=build /app/publish .
# Usuário não-root já existente nas imagens oficiais do .NET
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Controle_Financeiro.API.dll"]
