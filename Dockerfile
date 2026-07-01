# syntax=docker/dockerfile:1

# --- Build stage ---
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore first for better layer caching.
COPY WarehouseExecution.slnx ./
COPY src/WarehouseExecution.Api/WarehouseExecution.Api.csproj src/WarehouseExecution.Api/
COPY tests/WarehouseExecution.UnitTests/WarehouseExecution.UnitTests.csproj tests/WarehouseExecution.UnitTests/
COPY tests/WarehouseExecution.IntegrationTests/WarehouseExecution.IntegrationTests.csproj tests/WarehouseExecution.IntegrationTests/
RUN dotnet restore src/WarehouseExecution.Api/WarehouseExecution.Api.csproj

COPY . .
RUN dotnet publish src/WarehouseExecution.Api/WarehouseExecution.Api.csproj \
    -c Release -o /app/publish /p:UseAppHost=false

# --- Runtime stage ---
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

# Run as the built-in non-root user shipped with the .NET images.
USER $APP_UID

COPY --from=build /app/publish .
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "WarehouseExecution.Api.dll"]
