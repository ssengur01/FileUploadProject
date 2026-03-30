# Build Stage
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy csproj files and restore
COPY ["src/ApiGateways/HR.OcelotGateway/HR.OcelotGateway.csproj", "src/ApiGateways/HR.OcelotGateway/"]

RUN dotnet restore "src/ApiGateways/HR.OcelotGateway/HR.OcelotGateway.csproj"

# Copy everything else and build
COPY . .
WORKDIR "/src/src/ApiGateways/HR.OcelotGateway"
RUN dotnet build "HR.OcelotGateway.csproj" -c Release -o /app/build

# Publish Stage
FROM build AS publish
RUN dotnet publish "HR.OcelotGateway.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Final Stage
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "HR.OcelotGateway.dll"]
