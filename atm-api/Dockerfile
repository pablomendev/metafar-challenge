# Build context: metafar-challenge/ (docker-compose context: ..)
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Restore — copy only .csproj files first (layer cache)
COPY atm-api/NuGet.config .
COPY atm-api/AtmApi.sln .
COPY atm-api/src/AtmApi.Api/AtmApi.Api.csproj src/AtmApi.Api/
COPY atm-api/src/AtmApi.Application/AtmApi.Application.csproj src/AtmApi.Application/
COPY atm-api/src/AtmApi.Domain/AtmApi.Domain.csproj src/AtmApi.Domain/
COPY atm-api/src/AtmApi.Infrastructure/AtmApi.Infrastructure.csproj src/AtmApi.Infrastructure/
RUN dotnet restore src/AtmApi.Api/AtmApi.Api.csproj

# Publish
COPY atm-api/src/ src/
RUN dotnet publish src/AtmApi.Api -c Release -o /app/publish --no-restore

# Migration bundle — compiled into the image so entrypoint can apply migrations at startup
RUN dotnet tool install --global dotnet-ef --version 8.*
ENV PATH="${PATH}:/root/.dotnet/tools"
RUN dotnet ef migrations bundle \
    --project src/AtmApi.Infrastructure \
    --startup-project src/AtmApi.Api \
    --self-contained \
    -r linux-x64 \
    -o /app/publish/efbundle

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
RUN apt-get update && apt-get install -y curl && rm -rf /var/lib/apt/lists/*
COPY --from=build /app/publish .
COPY atm-api/entrypoint.sh /entrypoint.sh
RUN chmod +x /entrypoint.sh
ENTRYPOINT ["/entrypoint.sh"]
