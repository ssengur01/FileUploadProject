# Build Stage
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy csproj files and restore
COPY ["src/Services/Identity/HR.Identity.API/HR.Identity.API.csproj", "src/Services/Identity/HR.Identity.API/"]
COPY ["src/Services/Identity/HR.Identity.Application/HR.Identity.Application.csproj", "src/Services/Identity/HR.Identity.Application/"]
COPY ["src/Services/Identity/HR.Identity.Domain/HR.Identity.Domain.csproj", "src/Services/Identity/HR.Identity.Domain/"]
COPY ["src/Services/Identity/HR.Identity.Infrastructure/HR.Identity.Infrastructure.csproj", "src/Services/Identity/HR.Identity.Infrastructure/"]
COPY ["src/Shared/HR.Shared.Core/HR.Shared.Core.csproj", "src/Shared/HR.Shared.Core/"]
COPY ["src/Shared/HR.Shared.Infrastructure/HR.Shared.Infrastructure.csproj", "src/Shared/HR.Shared.Infrastructure/"]
COPY ["src/Shared/HR.Shared.Messaging/HR.Shared.Messaging.csproj", "src/Shared/HR.Shared.Messaging/"]
COPY ["src/Shared/HR.Shared.Contracts/HR.Shared.Contracts.csproj", "src/Shared/HR.Shared.Contracts/"]

RUN dotnet restore "src/Services/Identity/HR.Identity.API/HR.Identity.API.csproj"

# Copy everything else and build
COPY . .
WORKDIR "/src/src/Services/Identity/HR.Identity.API"
RUN dotnet build "HR.Identity.API.csproj" -c Release -o /app/build

# Publish Stage
FROM build AS publish
RUN dotnet publish "HR.Identity.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Final Stage
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "HR.Identity.API.dll"]
