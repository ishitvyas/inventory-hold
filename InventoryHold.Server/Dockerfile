# This stage is used when running from VS in fast mode (Default for Debug configuration)
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080
EXPOSE 8081

# This stage is used to build the service project
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["InventoryHold.Server/InventoryHold.Server.csproj", "InventoryHold.Server/"]
COPY ["InventoryHold.Contracts/InventoryHold.Contracts.csproj", "InventoryHold.Contracts/"]
COPY ["InventoryHold.Domain/InventoryHold.Domain.csproj", "InventoryHold.Domain/"]
COPY ["InventoryHold.Infrastructure/InventoryHold.Infrastructure.csproj", "InventoryHold.Infrastructure/"]
RUN dotnet restore "./InventoryHold.Server/InventoryHold.Server.csproj" -p:BuildingInsideDocker=true
COPY InventoryHold.Contracts/ InventoryHold.Contracts/
COPY InventoryHold.Domain/ InventoryHold.Domain/
COPY InventoryHold.Infrastructure/ InventoryHold.Infrastructure/
COPY InventoryHold.Server/ InventoryHold.Server/
WORKDIR "/src/InventoryHold.Server"
RUN dotnet build "./InventoryHold.Server.csproj" -c $BUILD_CONFIGURATION -o /app/build -p:BuildingInsideDocker=true

# This stage is used to publish the service project to be copied to the final stage
FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./InventoryHold.Server.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false -p:BuildingInsideDocker=true

# This stage is used in production or when running from VS in regular mode
FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "InventoryHold.Server.dll"]
