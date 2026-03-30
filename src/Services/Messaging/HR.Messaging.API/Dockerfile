# Build Stage
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy csproj files and restore
COPY ["src/Services/Messaging/HR.Messaging.API/HR.Messaging.API.csproj", "src/Services/Messaging/HR.Messaging.API/"]
COPY ["src/Services/Messaging/HR.Messaging.Application/HR.Messaging.Application.csproj", "src/Services/Messaging/HR.Messaging.Application/"]
COPY ["src/Services/Messaging/HR.Messaging.Domain/HR.Messaging.Domain.csproj", "src/Services/Messaging/HR.Messaging.Domain/"]
COPY ["src/Services/Messaging/HR.Messaging.Infrastructure/HR.Messaging.Infrastructure.csproj", "src/Services/Messaging/HR.Messaging.Infrastructure/"]
COPY ["src/Shared/HR.Shared.Core/HR.Shared.Core.csproj", "src/Shared/HR.Shared.Core/"]
COPY ["src/Shared/HR.Shared.Infrastructure/HR.Shared.Infrastructure.csproj", "src/Shared/HR.Shared.Infrastructure/"]
COPY ["src/Shared/HR.Shared.Messaging/HR.Shared.Messaging.csproj", "src/Shared/HR.Shared.Messaging/"]
COPY ["src/Shared/HR.Shared.Contracts/HR.Shared.Contracts.csproj", "src/Shared/HR.Shared.Contracts/"]

RUN dotnet restore "src/Services/Messaging/HR.Messaging.API/HR.Messaging.API.csproj"

# Copy everything else and build
COPY . .
WORKDIR "/src/src/Services/Messaging/HR.Messaging.API"
RUN dotnet build "HR.Messaging.API.csproj" -c Release -o /app/build

# Publish Stage
FROM build AS publish
RUN dotnet publish "HR.Messaging.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Final Stage
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "HR.Messaging.API.dll"]
