# API do Galo Irlanda para o Fly.io (ADR 0007, 0018). Contexto de build: apps/api.
#   fly deploy            (a partir de apps/api; o fly.toml aponta para este arquivo)
#   docker build -t galo-api apps/api

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore primeiro, só com os arquivos de projeto: o cache do Docker reaproveita enquanto as dependências não mudam.
COPY Directory.Build.props Directory.Packages.props nuget.config dotnet-tools.json ./
COPY src/GaloIrlanda.Api/GaloIrlanda.Api.csproj src/GaloIrlanda.Api/
RUN dotnet restore src/GaloIrlanda.Api -r linux-x64 -p:PublishReadyToRun=true
RUN dotnet tool restore

COPY src/ src/
RUN dotnet publish src/GaloIrlanda.Api -c Release -r linux-x64 --self-contained false --no-restore \
    -p:PublishReadyToRun=true -o /app

# Migrations num executável: roda no release_command do Fly, antes de trocar as máquinas (ADR 0005).
# Lê ConnectionStrings__Db dos segredos do app, como a API.
RUN dotnet ef migrations bundle --project src/GaloIrlanda.Api --configuration Release \
    -r linux-x64 --output /app/efbundle --force

# Chiseled "extra": sem shell e sem root, mas com ICU e tzdata (fuso de Dublin, ADR 0009).
FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble-chiseled-extra
WORKDIR /app
COPY --from=build /app .
# A imagem escuta na 8080 (ASPNETCORE_HTTP_PORTS); o fly.toml usa a mesma porta.
# A imagem base já vem com ENTRYPOINT ["dotnet"] e o release_command do Fly só substitui o CMD:
# sem limpar o ENTRYPOINT, o Fly rodaria `dotnet /app/efbundle`, que não é uma dll.
ENTRYPOINT []
CMD ["dotnet", "GaloIrlanda.Api.dll"]
